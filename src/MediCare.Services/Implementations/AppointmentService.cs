using System.Globalization;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using MediCare.Services.Rules;
using MediCare.Services.Time;
using Microsoft.Extensions.Logging;
using MediCare.Services.Security;

namespace MediCare.Services.Implementations
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IPatientRepository _patientRepository;
        private readonly IDoctorVacationRepository _vacationRepository;
        private readonly IAvailabilityService _availabilityService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;
        private readonly ILogger<AppointmentService> _logger;
        private const int BatchSize = 100;
        private const int MaxBatchesPerRun = 10;

        public AppointmentService(
            IAppointmentRepository appointmentRepository,
            IDoctorRepository doctorRepository,
            IPatientRepository patientRepository,
            IDoctorVacationRepository vacationRepository,
            IAvailabilityService availabilityService,
            IUnitOfWork unitOfWork,
            INotificationService notificationService,
            ILogger<AppointmentService> logger)
        {
            _appointmentRepository = appointmentRepository;
            _doctorRepository = doctorRepository;
            _patientRepository = patientRepository;
            _vacationRepository = vacationRepository;
            _availabilityService = availabilityService;
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<AppointmentDto> CreateAsync(int userId, CreateAppointmentDto dto)
        {
            if (dto == null)
            {
                throw new BadRequestException("The appointment data is required.");
            }

            Patient patient = await GetPatientAsync(userId);

            if (dto.DoctorId <= 0)
            {
                throw new BadRequestException("The doctor id is required.");
            }

            if (dto.StartDateTimeUtc.Kind == DateTimeKind.Unspecified)
            {
                throw new BadRequestException("The start time must be in UTC and end with Z, for example 2026-12-06T07:30:00Z.");
            }

            DateTime startUtc = dto.StartDateTimeUtc.ToUniversalTime();
            DateTime nowUtc = DateTime.UtcNow;

            if (startUtc <= nowUtc)
            {
                throw new BadRequestException("The appointment time must be in the future.");
            }

            Doctor? doctor = await _doctorRepository.GetByIdAsync(dto.DoctorId);

            if (doctor == null
                || doctor.ApprovalStatus != DoctorApprovalStatus.Approved
                || !doctor.User.IsActive)
            {
                throw new NotFoundException("The doctor was not found.");
            }

            AvailabilitySlotDto? slot = await _availabilityService.FindScheduledSlotAsync(doctor.DoctorId, startUtc);
            if (slot == null)
            {
                throw new BadRequestException("The selected time is not an available slot for this doctor.");
            }

            Appointment appointment = new Appointment
            {
                DoctorId = doctor.DoctorId,
                PatientId = patient.PatientId,
                AppointmentDate = CairoTime.DateFromUtc(slot.StartDateTimeUtc),   // D1
                StartDateTimeUtc = slot.StartDateTimeUtc,
                EndDateTimeUtc = slot.EndDateTimeUtc,
                Status = AppointmentStatus.Pending,
                Reason = CleanText(dto.Reason),
                Notes = CleanText(dto.Notes),
                CreatedAtUtc = nowUtc
            };

            DateTime pendingCreatedAfterUtc = nowUtc.AddHours(-AppointmentRules.PendingResponseHours);

            // the lock makes two booking requests for the same doctor run one after the other,
            await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _unitOfWork.AcquireDoctorLockAsync(doctor.DoctorId);

                bool slotTaken = await _appointmentRepository.HasBlockingOverlapAsync(
                    doctor.DoctorId,
                    appointment.StartDateTimeUtc,
                    appointment.EndDateTimeUtc,
                    nowUtc,
                    pendingCreatedAfterUtc);

                if (slotTaken)
                {
                    throw new ConflictException("This time slot has just been taken. Please choose another slot.");
                }

                await _appointmentRepository.AddAsync(appointment);
                await _unitOfWork.CommitAsync();
            }
            catch
            {
                await _unitOfWork.RollbackAsync();
                throw;
            }

            await NotifyDoctorAsync(doctor.UserId, appointment.StartDateTimeUtc);

            Appointment? saved = await _appointmentRepository.GetByIdWithDetailsAsync(appointment.AppointmentId);
            if (saved == null)
            {
                throw new NotFoundException("The appointment was not found.");
            }

            return MapToDto(saved, nowUtc);
        }

        public async Task<PagedResultDto<AppointmentDto>> GetPatientAppointmentsAsync(int userId, AppointmentQueryDto query)
        {
            Patient patient = await GetPatientAsync(userId);

            await ExpireDueAsync(new AppointmentFilter { PatientId = patient.PatientId }, BatchSize);

            AppointmentFilter filter = BuildFilter(query);
            filter.PatientId = patient.PatientId;

            return await GetPageAsync(filter, query);
        }

        public async Task<PagedResultDto<AppointmentDto>> GetDoctorAppointmentsAsync(int userId, AppointmentQueryDto query)
        {
            Doctor doctor = await GetApprovedDoctorAsync(userId);

            await ExpireDueAsync(new AppointmentFilter { DoctorId = doctor.DoctorId }, BatchSize);

            AppointmentFilter filter = BuildFilter(query);
            filter.DoctorId = doctor.DoctorId;

            return await GetPageAsync(filter, query, includePatientDetails: true);
        }

        public async Task<AppointmentDto> GetByIdAsync(int userId, string role, int appointmentId)
        {
            Appointment? appointment = await _appointmentRepository.GetByIdWithDetailsAsync(appointmentId);
            if (appointment == null)
            {
                throw new NotFoundException("The appointment was not found.");
            }

            // Lazy guard 
            if (appointment.Status == AppointmentStatus.Pending
                && AppointmentRules.IsPendingExpired(appointment.CreatedAtUtc, appointment.StartDateTimeUtc, DateTime.UtcNow))
            {
                await ExpireDueAsync(new AppointmentFilter { AppointmentId = appointmentId }, 1);

                appointment = await _appointmentRepository.GetByIdWithDetailsAsync(appointmentId);
                if (appointment == null)
                {
                    throw new NotFoundException("The appointment was not found.");
                }
            }

            DateTime nowUtc = DateTime.UtcNow;

            if (role == RoleNames.Patient)
            {
                Patient patient = await GetPatientAsync(userId);

                if (appointment.PatientId != patient.PatientId)
                {
                    throw new NotFoundException("The appointment was not found.");
                }

                return MapToDto(appointment, nowUtc);
            }

            if (role == RoleNames.Doctor)
            {
                Doctor doctor = await GetApprovedDoctorAsync(userId);

                if (appointment.DoctorId != doctor.DoctorId)
                {
                    throw new NotFoundException("The appointment was not found.");
                }

                AppointmentDto dto = MapToDto(appointment, nowUtc);

                // only the assigned doctor sees age and allergies
                dto.PatientAge = CalculateAge(appointment.Patient.DateOfBirth);
                dto.PatientAllergies = appointment.Patient.Allergies;
                return dto;
            }

            if (role == RoleNames.Admin)
            {
                return MapToDto(appointment, nowUtc);
            }

            throw new ForbiddenException("You are not allowed to view this appointment.");
        }

        // controller Admin role
        public async Task<PagedResultDto<AppointmentDto>> GetAllAppointmentsAsync(AdminAppointmentQueryDto query)
        {
            await ExpireDueAsync(new AppointmentFilter { DoctorId = query.DoctorId, PatientId = query.PatientId }, BatchSize);

            AppointmentFilter filter = BuildFilter(query);
            filter.DoctorId = query.DoctorId;
            filter.PatientId = query.PatientId;
            filter.Search = query.Search;

            return await GetPageAsync(filter, query);
        }

        public async Task<AppointmentDto> ConfirmAsync(int userId, int appointmentId)
        {
            Appointment appointment = await GetAssignedAppointmentAsync(userId, appointmentId);
            DateTime nowUtc = DateTime.UtcNow;

            await EnsurePendingAndNotExpiredAsync(appointment, nowUtc);

            // a Confirmed appointment must not sit inside a vacation
            //  Pending,doctor has to decide here
            List<DoctorVacation> vacations = await _vacationRepository.GetOverlappingAsync(
                appointment.DoctorId, appointment.AppointmentDate, appointment.AppointmentDate);

            if (vacations.Count > 0)
            {
                throw new ConflictException("The appointment is inside a vacation period. Reject it or remove the vacation first.");
            }

            appointment.Status = AppointmentStatus.Confirmed;
            await _appointmentRepository.UpdateAsync(appointment);

            await SendNotificationAsync(
                appointment.Patient.UserId,
                NotificationType.AppointmentConfirmed,
                "Appointment confirmed",
                "Your appointment on " + FormatCairo(appointment.StartDateTimeUtc) + " (Cairo time) was confirmed.");

            return MapToDto(appointment, nowUtc);
        }

        public async Task<AppointmentDto> RejectAsync(int userId, int appointmentId, RejectAppointmentDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Reason))
            {
                throw new BadRequestException("A rejection reason is required.");
            }

            Appointment appointment = await GetAssignedAppointmentAsync(userId, appointmentId);
            DateTime nowUtc = DateTime.UtcNow;

            await EnsurePendingAndNotExpiredAsync(appointment, nowUtc);

            appointment.Status = AppointmentStatus.Rejected;
            appointment.RejectionReason = dto.Reason.Trim();
            await _appointmentRepository.UpdateAsync(appointment);

            await SendNotificationAsync(
                appointment.Patient.UserId,
                NotificationType.AppointmentRejected,
                "Appointment rejected",
                "Your appointment request for " + FormatCairo(appointment.StartDateTimeUtc)
                    + " (Cairo time) was rejected. Open the appointment to see the reason.");

            return MapToDto(appointment, nowUtc);
        }

        // only a Confirmed appointment, and only after its start time
        public async Task<AppointmentDto> CompleteAsync(int userId, int appointmentId)
        {
            Appointment appointment = await GetAssignedAppointmentAsync(userId, appointmentId);
            DateTime nowUtc = DateTime.UtcNow;

            EnsureConfirmedAndStarted(appointment, nowUtc, "completed");

            appointment.Status = AppointmentStatus.Completed;
            await _appointmentRepository.UpdateAsync(appointment);

            return MapToDto(appointment, nowUtc);
        }

        public async Task<AppointmentDto> NoShowAsync(int userId, int appointmentId)
        {
            Appointment appointment = await GetAssignedAppointmentAsync(userId, appointmentId);
            DateTime nowUtc = DateTime.UtcNow;

            EnsureConfirmedAndStarted(appointment, nowUtc, "marked as no-show");

            appointment.Status = AppointmentStatus.NoShow;
            await _appointmentRepository.UpdateAsync(appointment);

            return MapToDto(appointment, nowUtc);
        }

        public async Task<AppointmentDto> CancelAsync(int userId, string role, int appointmentId)
        {
            bool isAdmin = role == RoleNames.Admin;
            Appointment appointment;

            if (isAdmin)
            {
                appointment = await FindForUpdateAsync(appointmentId);
            }
            else if (role == RoleNames.Patient)
            {
                appointment = await GetOwnAppointmentForUpdateAsync(userId, appointmentId);
            }
            else
            {
                throw new ForbiddenException("You are not allowed to cancel this appointment.");
            }

            DateTime nowUtc = DateTime.UtcNow;

            if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Confirmed)
            {
                throw new ConflictException("Only a pending or confirmed appointment can be cancelled.");
            }

            if (!isAdmin
                && !AppointmentRules.PatientCanChange(appointment.Status, appointment.StartDateTimeUtc, nowUtc))
            {
                throw new ConflictException("Changes need more than 24 hours' notice.");
            }

            appointment.Status = AppointmentStatus.Cancelled;
            await _appointmentRepository.UpdateAsync(appointment);

            string when = FormatCairo(appointment.StartDateTimeUtc);

            if (isAdmin)
            {
                await SendNotificationAsync(
                    appointment.Patient.UserId,
                    NotificationType.AppointmentCancelled,
                    "Appointment cancelled",
                    "Your appointment on " + when + " (Cairo time) was cancelled by the clinic.");

                await SendNotificationAsync(
                    appointment.Doctor.UserId,
                    NotificationType.AppointmentCancelled,
                    "Appointment cancelled",
                    "The appointment on " + when + " (Cairo time) was cancelled by the clinic.");
            }
            else
            {
                await SendNotificationAsync(
                    appointment.Doctor.UserId,
                    NotificationType.AppointmentCancelled,
                    "Appointment cancelled",
                    "A patient cancelled the appointment on " + when + " (Cairo time).");
            }

            return MapToDto(appointment, nowUtc);
        }

        public async Task<AppointmentDto> RescheduleAsync(int userId, int appointmentId, RescheduleAppointmentDto dto)
        {
            if (dto == null)
            {
                throw new BadRequestException("The new time is required.");
            }

            if (dto.NewStartDateTimeUtc.Kind == DateTimeKind.Unspecified)
            {
                throw new BadRequestException("The new time must be in UTC and end with Z, for example 2026-12-07T08:00:00Z.");
            }

            DateTime newStartUtc = dto.NewStartDateTimeUtc.ToUniversalTime();
            DateTime nowUtc = DateTime.UtcNow;

            Appointment appointment = await GetOwnAppointmentForUpdateAsync(userId, appointmentId);

            if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Confirmed)
            {
                throw new ConflictException("Only a pending or confirmed appointment can be rescheduled.");
            }

            if (appointment.Status == AppointmentStatus.Pending
                && AppointmentRules.IsPendingExpired(appointment.CreatedAtUtc, appointment.StartDateTimeUtc, nowUtc))
            {
                throw new ConflictException("This request has expired.");
            }

            if (!AppointmentRules.PatientCanChange(appointment.Status, appointment.StartDateTimeUtc, nowUtc))
            {
                throw new ConflictException("Changes need more than 24 hours' notice.");
            }

            if (newStartUtc <= nowUtc)
            {
                throw new BadRequestException("The new time must be in the future.");
            }

            if (newStartUtc == appointment.StartDateTimeUtc)
            {
                throw new BadRequestException("The new time is the same as the current time.");
            }

            Doctor? doctor = await _doctorRepository.GetByIdAsync(appointment.DoctorId);
            if (doctor == null
                || doctor.ApprovalStatus != DoctorApprovalStatus.Approved
                || !doctor.User.IsActive)
            {
                throw new NotFoundException("The doctor was not found.");
            }

            AvailabilitySlotDto? slot = await _availabilityService.FindScheduledSlotAsync(doctor.DoctorId, newStartUtc);
            if (slot == null)
            {
                throw new BadRequestException("The selected time is not an available slot for this doctor.");
            }

            DateTime oldStartUtc = appointment.StartDateTimeUtc;
            DateTime pendingCreatedAfterUtc = nowUtc.AddHours(-AppointmentRules.PendingResponseHours);

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _unitOfWork.AcquireDoctorLockAsync(doctor.DoctorId);

                bool slotTaken = await _appointmentRepository.HasBlockingOverlapAsync(
                    doctor.DoctorId,
                    slot.StartDateTimeUtc,
                    slot.EndDateTimeUtc,
                    nowUtc,
                    pendingCreatedAfterUtc,
                    appointment.AppointmentId);

                if (slotTaken)
                {
                    throw new ConflictException("This time slot has just been taken. Please choose another slot.");
                }

                appointment.StartDateTimeUtc = slot.StartDateTimeUtc;
                appointment.EndDateTimeUtc = slot.EndDateTimeUtc;
                appointment.AppointmentDate = CairoTime.DateFromUtc(slot.StartDateTimeUtc);   // D1

                await _appointmentRepository.UpdateAsync(appointment);
                await _unitOfWork.CommitAsync();
            }
            catch
            {
                await _unitOfWork.RollbackAsync();
                throw;
            }

            await SendNotificationAsync(
                doctor.UserId,
                NotificationType.AppointmentRescheduled,
                "Appointment rescheduled",
                "A patient moved an appointment from " + FormatCairo(oldStartUtc)
                    + " to " + FormatCairo(appointment.StartDateTimeUtc) + " (Cairo time).");

            return MapToDto(appointment, nowUtc);
        }

        private async Task<Appointment> FindForUpdateAsync(int appointmentId)
        {
            Appointment? appointment = await _appointmentRepository.GetByIdForUpdateAsync(appointmentId);
            if (appointment == null)
            {
                throw new NotFoundException("The appointment was not found.");
            }

            return appointment;
        }

        // The appointment must belong to this patient
        private async Task<Appointment> GetOwnAppointmentForUpdateAsync(int userId, int appointmentId)
        {
            Patient patient = await GetPatientAsync(userId);
            Appointment appointment = await FindForUpdateAsync(appointmentId);

            if (appointment.PatientId != patient.PatientId)
            {
                throw new NotFoundException("The appointment was not found.");
            }

            return appointment;
        }
        private async Task<Appointment> GetAssignedAppointmentAsync(int userId, int appointmentId)
        {
            Doctor doctor = await GetApprovedDoctorAsync(userId);

            Appointment? appointment = await _appointmentRepository.GetByIdForUpdateAsync(appointmentId);
            if (appointment == null || appointment.DoctorId != doctor.DoctorId)
            {
                throw new NotFoundException("The appointment was not found.");
            }

            return appointment;
        }

        // Lazy guard , an expired Pending request cannot be answered even if the background job has not run yet
        private async Task EnsurePendingAndNotExpiredAsync(Appointment appointment, DateTime nowUtc)
        {
            if (appointment.Status != AppointmentStatus.Pending)
            {
                throw new ConflictException("This request was already processed.");
            }

            if (AppointmentRules.IsPendingExpired(appointment.CreatedAtUtc, appointment.StartDateTimeUtc, nowUtc))
            {
                await ExpireDueAsync(new AppointmentFilter { AppointmentId = appointment.AppointmentId }, 1);
                throw new ConflictException("This request has expired.");
            }
        }

        private static void EnsureConfirmedAndStarted(Appointment appointment, DateTime nowUtc, string action)
        {
            if (appointment.Status != AppointmentStatus.Confirmed)
            {
                throw new ConflictException("Only a confirmed appointment can be " + action + ".");
            }

            if (nowUtc < appointment.StartDateTimeUtc)
            {
                throw new ConflictException("The appointment has not started yet.");
            }
        }

        public async Task<int> ExpirePendingAppointmentsAsync()
        {
            int total = 0;

            for (int batch = 0; batch < MaxBatchesPerRun; batch++)
            {
                int cancelled = await ExpireDueAsync(new AppointmentFilter(), BatchSize);
                total += cancelled;

                if (cancelled < BatchSize)
                {
                    break; // nothing more to do for now
                }
            }

            return total;
        }

        // Cancels the due Pending appointments and notifies each patient
        private async Task<int> ExpireDueAsync(AppointmentFilter scope, int maxCount)
        {
            DateTime nowUtc = DateTime.UtcNow;
            DateTime createdAtOrBeforeUtc = nowUtc.AddHours(-AppointmentRules.PendingResponseHours);

            List<Appointment> due = await _appointmentRepository.GetExpiredPendingAsync(
                scope, nowUtc, createdAtOrBeforeUtc, maxCount);

            int cancelledCount = 0;

            foreach (Appointment appointment in due)
            {
                bool cancelled = await _appointmentRepository.TryCancelExpiredAsync(
                    appointment.AppointmentId, nowUtc, createdAtOrBeforeUtc);

                if (!cancelled)
                {
                    continue; 
                }

                cancelledCount++;

                await SendNotificationAsync(
                    appointment.Patient.UserId,
                    NotificationType.AppointmentCancelled,
                    "Appointment request expired",
                    "Your appointment request for " + FormatCairo(appointment.StartDateTimeUtc)
                        + " (Cairo time) expired because the doctor did not respond, so it was cancelled.");
            }

            return cancelledCount;
        }

        private static AppointmentFilter BuildFilter(AppointmentQueryDto query)
        {
            if (query.From.HasValue && query.To.HasValue && query.To.Value < query.From.Value)
            {
                throw new BadRequestException("The 'to' date cannot be before the 'from' date.");
            }

            AppointmentFilter filter = new AppointmentFilter();
            filter.Status = query.Status;
            filter.From = query.From;
            filter.To = query.To;
            filter.Ascending = query.Ascending;
            return filter;
        }

        private async Task<PagedResultDto<AppointmentDto>> GetPageAsync(
            AppointmentFilter filter, AppointmentQueryDto query, bool includePatientDetails = false)
        {
            int page = query.Page;
            if (page < 1)
            {
                page = 1;
            }

            int pageSize = query.PageSize;
            if (pageSize < 1)
            {
                pageSize = 20;
            }

            if (pageSize > 100)
            {
                pageSize = 100;
            }

            DateTime nowUtc = DateTime.UtcNow;

            List<Appointment> appointments = await _appointmentRepository.GetPageAsync(filter, page, pageSize);
            int totalCount = await _appointmentRepository.CountAsync(filter);

            PagedResultDto<AppointmentDto> result = new PagedResultDto<AppointmentDto>();
            foreach (Appointment appointment in appointments)
            {
                AppointmentDto dto = MapToDto(appointment, nowUtc);

                if (includePatientDetails)
                {
                    // only the assigned doctor sees age and allergies
                    dto.PatientAge = CalculateAge(appointment.Patient.DateOfBirth);
                    dto.PatientAllergies = appointment.Patient.Allergies;
                }

                result.Items.Add(dto);
            }

            result.Page = page;
            result.PageSize = pageSize;
            result.TotalCount = totalCount;
            return result;
        }

        private async Task<Doctor> GetApprovedDoctorAsync(int userId)
        {
            if (userId <= 0)
            {
                throw new UnauthorizedException("A valid user account is required.");
            }

            Doctor? doctor = await _doctorRepository.GetByUserIdAsync(userId);
            if (doctor == null)
            {
                throw new ForbiddenException("A doctor profile is required.");
            }

            if (doctor.ApprovalStatus != DoctorApprovalStatus.Approved)
            {
                throw new ForbiddenException("The doctor account must be approved.");
            }

            return doctor;
        }

        private static int CalculateAge(DateOnly dateOfBirth)
        {
            DateOnly today = CairoTime.Today();

            int age = today.Year - dateOfBirth.Year;
            if (dateOfBirth > today.AddYears(-age))
            {
                age--; // the birthday has not come yet this year
            }

            return age;
        }

        private async Task<Patient> GetPatientAsync(int userId)
        {
            if (userId <= 0)
            {
                throw new UnauthorizedException("A valid user account is required.");
            }

            Patient? patient = await _patientRepository.GetByUserIdAsync(userId);
            if (patient == null)
            {
                throw new ForbiddenException("A patient profile is required.");
            }

            return patient;
        }

        // the text has no medical details no reason, no notes
        private async Task NotifyDoctorAsync(int doctorUserId, DateTime startUtc)
        {
            await SendNotificationAsync(
                doctorUserId,
                NotificationType.AppointmentBooked,
                "New appointment request",
                "A patient requested an appointment on " + FormatCairo(startUtc) + " (Cairo time).");
        }

   
        private async Task SendNotificationAsync(int userId, NotificationType type, string title, string message)
        {
            try
            {
                await _notificationService.CreateAsync(userId, type, title, message);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "A notification of type {Type} for user {UserId} could not be created.", type, userId);
            }
        }

        private static string FormatCairo(DateTime utc)
        {
            return CairoTime.FromUtc(utc).ToString("yyyy-MM-dd 'at' HH:mm", CultureInfo.InvariantCulture);
        }

        private static string? CleanText(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            return text.Trim();
        }

        private static AppointmentDto MapToDto(Appointment appointment, DateTime nowUtc)
        {
            bool canChange = AppointmentRules.PatientCanChange(appointment.Status, appointment.StartDateTimeUtc, nowUtc);

            return new AppointmentDto
            {
                AppointmentId = appointment.AppointmentId,
                DoctorId = appointment.DoctorId,
                DoctorName = appointment.Doctor.User.FullName,
                SpecializationName = appointment.Doctor.Specialization.Name,
                Location = appointment.Doctor.Location,
                PatientId = appointment.PatientId,
                PatientName = appointment.Patient.User.FullName,
                StartDateTimeUtc = appointment.StartDateTimeUtc,
                EndDateTimeUtc = appointment.EndDateTimeUtc,
                Status = appointment.Status,
                Reason = appointment.Reason,
                Notes = appointment.Notes,
                RejectionReason = appointment.RejectionReason,
                CreatedAtUtc = appointment.CreatedAtUtc,
                CanCancel = canChange,
                CanReschedule = canChange
            };
        }
    }
}