using System.Globalization;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using MediCare.Services.Rules;
using MediCare.Services.Time;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IPatientRepository _patientRepository;
        private readonly IAvailabilityService _availabilityService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;
        private readonly ILogger<AppointmentService> _logger;

        public AppointmentService(
            IAppointmentRepository appointmentRepository,
            IDoctorRepository doctorRepository,
            IPatientRepository patientRepository,
            IAvailabilityService availabilityService,
            IUnitOfWork unitOfWork,
            INotificationService notificationService,
            ILogger<AppointmentService> logger)
        {
            _appointmentRepository = appointmentRepository;
            _doctorRepository = doctorRepository;
            _patientRepository = patientRepository;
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

            // the start must be a slot of the doctor's schedule and not on a vacation day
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
            // so the overlap check below cannot be fooled by a request that has not been saved yet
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
            try
            {
                string when = CairoTime.FromUtc(startUtc).ToString("yyyy-MM-dd 'at' HH:mm", CultureInfo.InvariantCulture);

                await _notificationService.CreateAsync(
                    doctorUserId,
                    NotificationType.AppointmentBooked,
                    "New appointment request",
                    "A patient requested an appointment on " + when + " (Cairo time).");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "The booking notification for user {UserId} could not be created.", doctorUserId);
            }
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