using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class AdminService : IAdminService
    {
        private readonly IAdminRepository _adminRepository;
        private readonly INotificationService _notificationService;
        private readonly ILogger<AdminService> _logger;

        public AdminService(
            IAdminRepository adminRepository,
            INotificationService notificationService,
            ILogger<AdminService> logger)
        {
            _adminRepository = adminRepository;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<PagedResultDto<DoctorListItemDto>> GetDoctorsAsync(
            string? status, string? search, int page, int pageSize)
        {
            NormalizePaging(ref page, ref pageSize);
            return await _adminRepository.GetDoctorsAsync(ParseStatus(status), search, page, pageSize);
        }

        public async Task<DoctorListItemDto> ApproveDoctorAsync(int doctorId)
        {
            Doctor doctor = await GetDoctorForUpdateAsync(doctorId);

            if (doctor.ApprovalStatus == DoctorApprovalStatus.Approved)
            {
                throw new BadRequestException("This doctor is already approved.");
            }

            doctor.ApprovalStatus = DoctorApprovalStatus.Approved;
            await _adminRepository.SaveChangesAsync();

            // The doctor gets a notification, the same way the rest of the app notifies users.
            // Approval already succeeded, so a notification failure must not turn it into an error.
            await TryNotifyAsync(
                doctor.UserId,
                NotificationType.DoctorApproved,
                "Account approved",
                "Your doctor account was approved. Patients can book appointments with you now.");

            DoctorListItemDto? updated = await _adminRepository.GetDoctorAsync(doctorId);
            return updated ?? throw new NotFoundException("Doctor not found.");
        }

        public async Task<DoctorListItemDto> RejectDoctorAsync(int doctorId, string? reason)
        {
            Doctor doctor = await GetDoctorForUpdateAsync(doctorId);

            if (doctor.ApprovalStatus == DoctorApprovalStatus.Rejected)
            {
                throw new BadRequestException("This doctor is already rejected.");
            }

            doctor.ApprovalStatus = DoctorApprovalStatus.Rejected;
            await _adminRepository.SaveChangesAsync();

            string message = string.IsNullOrWhiteSpace(reason)
                ? "Your doctor account was not approved."
                : "Your doctor account was not approved. Reason: " + reason.Trim();

            await TryNotifyAsync(
                doctor.UserId,
                NotificationType.DoctorRejected,
                "Account not approved",
                message);

            DoctorListItemDto? updated = await _adminRepository.GetDoctorAsync(doctorId);
            return updated ?? throw new NotFoundException("Doctor not found.");
        }

        public async Task<PagedResultDto<PatientListItemDto>> GetPatientsAsync(
            string? search, int page, int pageSize)
        {
            NormalizePaging(ref page, ref pageSize);
            return await _adminRepository.GetPatientsAsync(search, page, pageSize);
        }

        public Task<List<SpecializationListItemDto>> GetSpecializationsAsync()
        {
            return _adminRepository.GetSpecializationsAsync();
        }

        public async Task<SpecializationListItemDto> CreateSpecializationAsync(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new BadRequestException("The specialization name is required.");
            }

            string trimmed = name.Trim();

            if (trimmed.Length > 100)
            {
                throw new BadRequestException("The specialization name cannot be longer than 100 characters.");
            }

            if (await _adminRepository.SpecializationExistsAsync(trimmed))
            {
                throw new ConflictException("A specialization with this name already exists.");
            }

            var specialization = new Specialization { Name = trimmed };
            await _adminRepository.AddSpecializationAsync(specialization);

            return new SpecializationListItemDto
            {
                SpecializationId = specialization.SpecializationId,
                Name = specialization.Name,
                DoctorCount = 0
            };
        }

        private async Task<Doctor> GetDoctorForUpdateAsync(int doctorId)
        {
            Doctor? doctor = await _adminRepository.GetDoctorForUpdateAsync(doctorId);

            if (doctor == null)
            {
                throw new NotFoundException("Doctor not found.");
            }

            return doctor;
        }

        private static DoctorApprovalStatus? ParseStatus(string? status)
        {
            if (string.IsNullOrWhiteSpace(status) ||
                status.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (Enum.TryParse(status, true, out DoctorApprovalStatus parsed))
            {
                return parsed;
            }

            throw new BadRequestException("The status must be Pending, Approved, Rejected or All.");
        }

        // The status change is already committed; only the announcement can fail here.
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

        private static void NormalizePaging(ref int page, ref int pageSize)
        {
            if (page < 1)
            {
                page = 1;
            }

            if (pageSize < 1)
            {
                pageSize = 10;
            }

            if (pageSize > 100)
            {
                pageSize = 100;
            }
        }
    }
}