using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations
{
    public class PatientService : IPatientService
    {
        public async Task<PatientProfileDto> GetProfileByUserIdAsync(int userId)
        {
            await Task.CompletedTask;
            return new PatientProfileDto
            {
                UserId = userId
            };
        }

        public async Task<PatientProfileDto> UpdateProfileByUserIdAsync(int userId, UpdatePatientProfileDto dto)
        {
            await Task.CompletedTask;
            return new PatientProfileDto
            {
                UserId = userId,
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                MedicalHistory = dto.MedicalHistory,
                Allergies = dto.Allergies
            };
        }

        public async Task<PatientProfileDto> GetProfileForStaffAsync(int patientId, int callerUserId, bool isAdmin)
        {
            await Task.CompletedTask;
            return new PatientProfileDto
            {
                PatientId = patientId
            };
        }
    }
}