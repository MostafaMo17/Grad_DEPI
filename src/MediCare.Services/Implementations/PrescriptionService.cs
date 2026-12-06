using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Implementations
{
    public class PrescriptionService : IPrescriptionService
    {
        private readonly IMedicalRecordRepository _medicalRecordRepository;
        private readonly IPrescriptionRepository _prescriptionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;
        private readonly ILogger<PrescriptionService> _logger;

        public PrescriptionService(
            IMedicalRecordRepository medicalRecordRepository,
            IPrescriptionRepository prescriptionRepository,
            IUnitOfWork unitOfWork,
            INotificationService notificationService,
            ILogger<PrescriptionService> logger)
        {
            _medicalRecordRepository = medicalRecordRepository;
            _prescriptionRepository = prescriptionRepository;
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<PrescriptionDto> CreatePrescriptionVersionAsync(
            CreatePrescriptionDto dto,
            int callerUserId,
            bool isDoctor)
        {
            if (!isDoctor)
            {
                throw new ForbiddenException("Only doctors can issue prescriptions.");
            }

            if (dto == null)
            {
                throw new BadRequestException("Prescription data is required.");
            }

            if (dto.MedicalRecordId <= 0)
            {
                throw new BadRequestException("A valid medical record is required.");
            }

            if (dto.Items == null || dto.Items.Count == 0)
            {
                throw new BadRequestException("At least one prescription item is required.");
            }

            MedicalRecord? medicalRecord = await _medicalRecordRepository
                .GetByIdAsync(dto.MedicalRecordId);

            if (medicalRecord == null)
            {
                throw new NotFoundException("Medical record not found.");
            }

            // Only the doctor assigned to the appointment may issue a prescription
            // for that medical record.
            if (medicalRecord.Appointment.Doctor.UserId != callerUserId)
            {
                throw new ForbiddenException(
                    "You are not authorized to issue a prescription for this medical record.");
            }

            foreach (PrescriptionItemDto item in dto.Items)
            {
                ValidateItem(item);
            }

            // Prescriptions are immutable: always append a new version, never edit an old one.
            int nextVersion = await _prescriptionRepository
                .GetNextVersionNumberAsync(dto.MedicalRecordId);

            Prescription prescription = new Prescription
            {
                MedicalRecordId = dto.MedicalRecordId,
                VersionNumber = nextVersion,
                Notes = Normalize(dto.Notes),
                IssuedAtUtc = DateTime.UtcNow,
                PrescriptionItems = dto.Items.Select(item => new PrescriptionItem
                {
                    MedicationName = item.MedicationName.Trim(),
                    Dose = item.Dose.Trim(),
                    Frequency = item.Frequency.Trim(),
                    Duration = item.Duration.Trim(),
                    Instructions = Normalize(item.Instructions)
                }).ToList()
            };

            await _prescriptionRepository.AddAsync(prescription);
            await _unitOfWork.SaveChangesAsync();

            // The prescription is already saved. A notification failure must never
            // make the doctor think the prescription was not created.
            try
            {
                await _notificationService.CreateAsync(
                    medicalRecord.Appointment.Patient.UserId,
                    NotificationType.PrescriptionIssued,
                    "Prescription issued",
                    "Your doctor issued a new prescription. Open it to see the details.",
                    "/Prescriptions/Details/" + prescription.PrescriptionId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Could not create the PrescriptionIssued notification for prescription {PrescriptionId}.",
                    prescription.PrescriptionId);
            }

            return MapToDto(prescription, isCurrent: true);
        }

        public async Task<IEnumerable<PrescriptionDto>> GetByMedicalRecordIdAsync(
            int medicalRecordId,
            int callerUserId,
            string role)
        {
            await EnsureCanAccessMedicalRecordAsync(medicalRecordId, callerUserId, role);

            IReadOnlyList<Prescription> prescriptions = await _prescriptionRepository
                .GetByMedicalRecordIdAsync(medicalRecordId);

            // The repository orders by VersionNumber descending, so the first row is current.
            return prescriptions
                .Select((prescription, index) => MapToDto(prescription, isCurrent: index == 0))
                .ToList();
        }

        public async Task<PrescriptionDto?> GetCurrentByMedicalRecordIdAsync(
            int medicalRecordId,
            int callerUserId,
            string role)
        {
            await EnsureCanAccessMedicalRecordAsync(medicalRecordId, callerUserId, role);

            Prescription? current = await _prescriptionRepository
                .GetCurrentByMedicalRecordIdAsync(medicalRecordId);

            return current == null ? null : MapToDto(current, isCurrent: true);
        }

        public async Task<PrescriptionDto> GetByIdAsync(
            int prescriptionId,
            int callerUserId,
            string role)
        {
            Prescription? prescription = await _prescriptionRepository.GetByIdAsync(prescriptionId);

            if (prescription == null)
            {
                throw new NotFoundException("Prescription not found.");
            }

            EnsureCanAccess(prescription.MedicalRecord, callerUserId, role);

            int? maxVersion = await _prescriptionRepository
                .GetMaxVersionNumberAsync(prescription.MedicalRecordId);

            return MapToDto(
                prescription,
                isCurrent: prescription.VersionNumber == maxVersion);
        }

        private async Task EnsureCanAccessMedicalRecordAsync(
            int medicalRecordId,
            int callerUserId,
            string role)
        {
            if (medicalRecordId <= 0)
            {
                throw new BadRequestException("A valid medical record is required.");
            }

            MedicalRecord? medicalRecord = await _medicalRecordRepository
                .GetByIdAsync(medicalRecordId);

            if (medicalRecord == null)
            {
                throw new NotFoundException("Medical record not found.");
            }

            EnsureCanAccess(medicalRecord, callerUserId, role);
        }

        private static void EnsureCanAccess(
            MedicalRecord medicalRecord,
            int callerUserId,
            string role)
        {
            bool isAdmin = string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);

            bool isOwningPatient =
                string.Equals(role, RoleNames.Patient, StringComparison.OrdinalIgnoreCase)
                && medicalRecord.Appointment.Patient.UserId == callerUserId;

            bool isAssignedDoctor =
                string.Equals(role, RoleNames.Doctor, StringComparison.OrdinalIgnoreCase)
                && medicalRecord.Appointment.Doctor.UserId == callerUserId;

            if (!isAdmin && !isOwningPatient && !isAssignedDoctor)
            {
                throw new ForbiddenException(
                    "You are not authorized to access prescriptions for this medical record.");
            }
        }

        private static void ValidateItem(PrescriptionItemDto item)
        {
            if (item == null)
            {
                throw new BadRequestException("Prescription items cannot be empty.");
            }

            if (string.IsNullOrWhiteSpace(item.MedicationName))
            {
                throw new BadRequestException("Each prescription item needs a medication name.");
            }

            if (string.IsNullOrWhiteSpace(item.Dose))
            {
                throw new BadRequestException("Each prescription item needs a dose.");
            }

            if (string.IsNullOrWhiteSpace(item.Frequency))
            {
                throw new BadRequestException("Each prescription item needs a frequency.");
            }

            if (string.IsNullOrWhiteSpace(item.Duration))
            {
                throw new BadRequestException("Each prescription item needs a duration.");
            }
        }

        private static PrescriptionDto MapToDto(Prescription prescription, bool isCurrent)
        {
            return new PrescriptionDto
            {
                PrescriptionId = prescription.PrescriptionId,
                MedicalRecordId = prescription.MedicalRecordId,
                VersionNumber = prescription.VersionNumber,
                IsCurrent = isCurrent,
                Notes = prescription.Notes,
                IssuedAtUtc = prescription.IssuedAtUtc,
                Items = prescription.PrescriptionItems
                    .OrderBy(i => i.PrescriptionItemId)
                    .Select(i => new PrescriptionItemDto
                    {
                        PrescriptionItemId = i.PrescriptionItemId,
                        MedicationName = i.MedicationName,
                        Dose = i.Dose,
                        Frequency = i.Frequency,
                        Duration = i.Duration,
                        Instructions = i.Instructions
                    })
                    .ToList()
            };
        }

        private static string? Normalize(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
