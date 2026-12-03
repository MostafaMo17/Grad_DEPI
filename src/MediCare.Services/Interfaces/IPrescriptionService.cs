using MediCare.Services.Dtos;

namespace MediCare.Services.Interfaces
{
    public interface IPrescriptionService
    {
        Task<PrescriptionDto> CreatePrescriptionVersionAsync(CreatePrescriptionDto dto, int callerUserId, bool isDoctor);
        Task<IEnumerable<PrescriptionDto>> GetByMedicalRecordIdAsync(int medicalRecordId, int callerUserId, string role);
        Task<PrescriptionDto?> GetCurrentByMedicalRecordIdAsync(int medicalRecordId, int callerUserId, string role);
        Task<PrescriptionDto> GetByIdAsync(int prescriptionId, int callerUserId, string role);
    }
}