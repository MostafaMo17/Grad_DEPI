using MediCare.Services.Dtos;

namespace MediCare.Services.Interfaces
{
    public interface IPatientService
    {
        Task<PatientProfileDto> GetProfileByUserIdAsync(int userId);
        Task<PatientProfileDto> UpdateProfileByUserIdAsync(int userId, UpdatePatientProfileDto dto);
        Task<PatientProfileDto> GetProfileForStaffAsync(int patientId, int callerUserId, bool isAdmin);
    }
}