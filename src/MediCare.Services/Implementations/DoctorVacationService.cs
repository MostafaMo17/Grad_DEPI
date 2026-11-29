using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using MediCare.Services.Time;

namespace MediCare.Services.Implementations
{
    public class DoctorVacationService : IDoctorVacationService
    {
        // Only to avoid an exception when we add one day to a very large date
        private const int MinYear = 2000;
        private const int MaxYear = 2100;

        private readonly IDoctorVacationRepository _vacationRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IAppointmentRepository _appointmentRepository;

        public DoctorVacationService(
            IDoctorVacationRepository vacationRepository,
            IDoctorRepository doctorRepository,
            IAppointmentRepository appointmentRepository)
        {
            _vacationRepository = vacationRepository;
            _doctorRepository = doctorRepository;
            _appointmentRepository = appointmentRepository;
        }

        public async Task<List<DoctorVacationDto>> GetMyVacationsAsync(int userId)
        {
            Doctor doctor = await GetApprovedDoctorAsync(userId);

            List<DoctorVacation> vacations = await _vacationRepository.GetByDoctorIdAsync(doctor.DoctorId);

            List<DoctorVacationDto> result = new List<DoctorVacationDto>();
            foreach (DoctorVacation vacation in vacations)
            {
                result.Add(MapToDto(vacation));
            }

            return result;
        }

        public async Task<DoctorVacationDto> CreateAsync(int userId, SaveDoctorVacationDto dto)
        {
            Doctor doctor = await GetApprovedDoctorAsync(userId);

            ValidateDates(dto);
            await EnsureNoConfirmedAppointmentAsync(doctor.DoctorId, dto.StartDate, dto.EndDate);

            DoctorVacation vacation = new DoctorVacation
            {
                DoctorId = doctor.DoctorId,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Reason = CleanReason(dto.Reason)
            };

            await _vacationRepository.AddAsync(vacation);

            return MapToDto(vacation);
        }

        public async Task<DoctorVacationDto> UpdateAsync(int userId, int vacationId, SaveDoctorVacationDto dto)
        {
            Doctor doctor = await GetApprovedDoctorAsync(userId);

            ValidateDates(dto);

            DoctorVacation? vacation = await _vacationRepository.GetByIdAsync(vacationId, doctor.DoctorId);
            if (vacation == null)
            {
                throw new NotFoundException("The vacation was not found.");
            }

            await EnsureNoConfirmedAppointmentAsync(doctor.DoctorId, dto.StartDate, dto.EndDate);

            vacation.StartDate = dto.StartDate;
            vacation.EndDate = dto.EndDate;
            vacation.Reason = CleanReason(dto.Reason);

            await _vacationRepository.UpdateAsync(vacation);

            return MapToDto(vacation);
        }

        public async Task DeleteAsync(int userId, int vacationId)
        {
            Doctor doctor = await GetApprovedDoctorAsync(userId);

            DoctorVacation? vacation = await _vacationRepository.GetByIdAsync(vacationId, doctor.DoctorId);
            if (vacation == null)
            {
                throw new NotFoundException("The vacation was not found.");
            }

            await _vacationRepository.DeleteAsync(vacation);
        }

        // The logged-in user must have an approved doctor profile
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

        private static void ValidateDates(SaveDoctorVacationDto? dto)
        {
            if (dto == null)
            {
                throw new BadRequestException("The vacation data is required.");
            }

            if (dto.StartDate.Year < MinYear || dto.StartDate.Year > MaxYear)
            {
                throw new BadRequestException("The start date is not valid.");
            }

            if (dto.EndDate.Year < MinYear || dto.EndDate.Year > MaxYear)
            {
                throw new BadRequestException("The end date is not valid.");
            }

            if (dto.EndDate < dto.StartDate)
            {
                throw new BadRequestException("The end date cannot be before the start date.");
            }
        }

        // a vacation cannot overlap an appointment that is already Confirmed
        private async Task EnsureNoConfirmedAppointmentAsync(int doctorId, DateOnly startDate, DateOnly endDate)
        {
            DateTime fromUtc = CairoTime.StartOfDayUtc(startDate);
            DateTime toUtc = CairoTime.StartOfDayUtc(endDate.AddDays(1));

            bool hasConflict = await _appointmentRepository.HasConfirmedOverlapAsync(doctorId, fromUtc, toUtc);

            if (hasConflict)
            {
                throw new ConflictException("The vacation period overlaps a confirmed appointment.");
            }
        }

        private static string? CleanReason(string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return null;
            }

            return reason.Trim();
        }

        private static DoctorVacationDto MapToDto(DoctorVacation vacation)
        {
            return new DoctorVacationDto
            {
                VacationId = vacation.VacationId,
                StartDate = vacation.StartDate,
                EndDate = vacation.EndDate,
                Reason = vacation.Reason
            };
        }
    }
}