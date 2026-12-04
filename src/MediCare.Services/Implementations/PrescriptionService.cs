using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations
{
    public class PrescriptionService : IPrescriptionService
    {
        public async Task<PrescriptionDto> CreatePrescriptionVersionAsync(CreatePrescriptionDto dto, int callerUserId, bool isDoctor)
        {
            if (!isDoctor)
            {
                throw new UnauthorizedAccessException("Only doctors can issue prescriptions.");
            }

            if (dto.Items == null || dto.Items.Count == 0)
            {
                throw new ArgumentException("At least one prescription item is required.");
            }

            int nextVersion = 1;

            Prescription prescription = new Prescription
            {
                MedicalRecordId = dto.MedicalRecordId,
                VersionNumber = nextVersion,
                Notes = dto.Notes,
                IssuedAtUtc = DateTime.UtcNow,
                PrescriptionItems = dto.Items.Select(item => new PrescriptionItem
                {
                    MedicationName = item.MedicationName,
                    Dose = item.Dose,
                    Frequency = item.Frequency,
                    Duration = item.Duration,
                    Instructions = item.Instructions
                }).ToList()
            };

            return MapToDto(prescription, isCurrent: true);
        }

        public async Task<IEnumerable<PrescriptionDto>> GetByMedicalRecordIdAsync(int medicalRecordId, int callerUserId, string role)
        {
            await Task.CompletedTask;
            return Enumerable.Empty<PrescriptionDto>();
        }

        public async Task<PrescriptionDto?> GetCurrentByMedicalRecordIdAsync(int medicalRecordId, int callerUserId, string role)
        {
            await Task.CompletedTask;
            return null;
        }

        public async Task<PrescriptionDto> GetByIdAsync(int prescriptionId, int callerUserId, string role)
        {
            await Task.CompletedTask;
            throw new KeyNotFoundException("Prescription not found.");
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
                Items = prescription.PrescriptionItems.Select(i => new PrescriptionItemDto
                {
                    PrescriptionItemId = i.PrescriptionItemId,
                    MedicationName = i.MedicationName,
                    Dose = i.Dose,
                    Frequency = i.Frequency,
                    Duration = i.Duration,
                    Instructions = i.Instructions
                }).ToList()
            };
        }
    }
}