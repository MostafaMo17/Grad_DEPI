using MediCare.Services.Entities;

namespace MediCare.Services.Interfaces
{
    public interface IPrescriptionRepository
    {
        Task<int> GetNextVersionNumberAsync(int medicalRecordId);

        Task<int?> GetMaxVersionNumberAsync(int medicalRecordId);

        Task<IReadOnlyList<Prescription>> GetByMedicalRecordIdAsync(int medicalRecordId);

        Task<Prescription?> GetCurrentByMedicalRecordIdAsync(int medicalRecordId);

        Task<Prescription?> GetByIdAsync(int prescriptionId);

        Task AddAsync(Prescription prescription);
    }
}
