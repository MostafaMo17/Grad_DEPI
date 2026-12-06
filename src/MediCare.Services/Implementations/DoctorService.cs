using MediCare.Services.Dtos;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class DoctorService : IDoctorService
    {
        private readonly IDoctorRepository _doctorRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;
        private readonly ILogger<DoctorService> _logger;

        public DoctorService(
            IDoctorRepository doctorRepository,
            IUnitOfWork unitOfWork,
            INotificationService notificationService,
            ILogger<DoctorService> logger)
        {
            _doctorRepository = doctorRepository;
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<IReadOnlyList<DoctorDto>> GetApprovedDoctorsAsync()
        {
            var doctors = await _doctorRepository.GetApprovedDoctorsAsync();

            return doctors.Select(d => new DoctorDto
            {
                DoctorId = d.DoctorId,
                FullName = d.User.FullName,
                Specialization = d.Specialization.Name,
                LicenseNumber = d.LicenseNumber,
                ConsultationFee = d.ConsultationFee,
                ProfileImage = d.ProfileImage,
                Location = d.Location
            }).ToList();
        }

        public async Task<IReadOnlyList<DoctorDto>> GetAllDoctorsAsync()
        {
            var doctors = await _doctorRepository.GetAllDoctorsAsync();

            return doctors.Select(d => new DoctorDto
            {
                DoctorId = d.DoctorId,
                FullName = d.User.FullName,
                Specialization = d.Specialization.Name,
                LicenseNumber = d.LicenseNumber,
                ConsultationFee = d.ConsultationFee,
                ProfileImage = d.ProfileImage,
                Location = d.Location,
                ApprovalStatus = d.ApprovalStatus.ToString()
            }).ToList();
        }

        public async Task<DoctorDto?> GetDoctorByIdAsync(int doctorId)
        {
            var doctor = await _doctorRepository.GetApprovedByIdAsync(doctorId);

            if (doctor == null)
                return null;

            return new DoctorDto
            {
                DoctorId = doctor.DoctorId,
                FullName = doctor.User.FullName,
                Specialization = doctor.Specialization.Name,
                LicenseNumber = doctor.LicenseNumber,
                ConsultationFee = doctor.ConsultationFee,
                ProfileImage = doctor.ProfileImage,
                Location = doctor.Location
            };
        }

        public async Task UpdateDoctorAsync(int doctorId, UpdateDoctorDto dto)
        {
            var doctor = await _doctorRepository.GetByIdForUpdateAsync(doctorId);

            if (doctor == null)
                throw new NotFoundException("Doctor not found.");

            doctor.LicenseNumber = dto.LicenseNumber;
            doctor.ConsultationFee = dto.ConsultationFee;
            doctor.ProfileImage = dto.ProfileImage;
            doctor.Location = dto.Location;

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task ApproveDoctorAsync(int doctorId)
        {
            var doctor = await GetPendingDoctorAsync(doctorId);

            doctor.ApprovalStatus = DoctorApprovalStatus.Approved;

            await _unitOfWork.SaveChangesAsync();

            await TryNotifyAsync(
                doctor.UserId,
                NotificationType.DoctorApproved,
                "Account approved",
                "Your doctor account was approved. Patients can book appointments with you now.");
        }

        public async Task RejectDoctorAsync(int doctorId)
        {
            var doctor = await GetPendingDoctorAsync(doctorId);

            doctor.ApprovalStatus = DoctorApprovalStatus.Rejected;

            await _unitOfWork.SaveChangesAsync();

            await TryNotifyAsync(
                doctor.UserId,
                NotificationType.DoctorRejected,
                "Account not approved",
                "Your doctor account was not approved.");
        }

        // The status change is already committed; a notification failure is logged, not rethrown.
        private async Task TryNotifyAsync(
            int userId,
            NotificationType type,
            string title,
            string message)
        {
            try
            {
                await _notificationService.CreateAsync(userId, type, title, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Could not create the {NotificationType} notification for user {UserId}.",
                    type,
                    userId);
            }
        }

        private async Task<MediCare.Services.Entities.Doctor>
            GetPendingDoctorAsync(int doctorId)
        {
            var doctor = await _doctorRepository.GetByIdForUpdateAsync(doctorId);

            if (doctor == null)
                throw new NotFoundException("Doctor not found.");

            if (doctor.ApprovalStatus != DoctorApprovalStatus.Pending)
            {
                throw new ConflictException(
                    "Only pending doctors can be approved or rejected.");
            }

            return doctor;
        }
    }
}
