using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using MediCare.Services.Time;

namespace MediCare.Services.Implementations
{
    public class PatientService : IPatientService
    {
        private readonly IPatientRepository _patientRepository;
        private readonly IUnitOfWork _unitOfWork;

        public PatientService(
            IPatientRepository patientRepository,
            IUnitOfWork unitOfWork)
        {
            _patientRepository = patientRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<PatientProfileDto> GetProfileByUserIdAsync(int userId)
        {
            // Patient profiles are created with the account during registration.
            // Here we resolve the profile that belongs to the authenticated user.
            Patient? patient = await _patientRepository.GetByUserIdWithUserAsync(userId);

            if (patient == null)
            {
                throw new NotFoundException("Patient profile was not found for this account.");
            }

            return MapToDto(patient);
        }

        public async Task<PatientProfileDto> UpdateProfileByUserIdAsync(int userId, UpdatePatientProfileDto dto)
        {
            if (dto == null)
            {
                throw new BadRequestException("Profile data is required.");
            }

            if (dto.DateOfBirth == default || dto.DateOfBirth > CairoTime.Today())
            {
                throw new BadRequestException("Date of birth is not valid.");
            }

            if (dto.Gender != Gender.Male && dto.Gender != Gender.Female)
            {
                throw new BadRequestException("Gender must be either Male or Female.");
            }

            Patient? patient = await _patientRepository.GetByUserIdForUpdateAsync(userId);

            if (patient == null)
            {
                throw new NotFoundException("Patient profile was not found for this account.");
            }

            // The authenticated patient can only update the profile loaded by their own user id.
            patient.DateOfBirth = dto.DateOfBirth;
            patient.Gender = dto.Gender;
            patient.MedicalHistory = Normalize(dto.MedicalHistory);
            patient.Allergies = Normalize(dto.Allergies);

            await _unitOfWork.SaveChangesAsync();

            return MapToDto(patient);
        }

        public async Task<PatientProfileDto> GetProfileForStaffAsync(int patientId, int callerUserId, bool isAdmin)
        {
            Patient? patient = await _patientRepository.GetByIdWithUserAsync(patientId);

            if (patient == null)
            {
                throw new NotFoundException("Patient not found.");
            }

            if (!isAdmin)
            {
                // An Admin may view any patient. A Doctor may only view patients
                // they have an appointment relationship with.
                bool canAccess = await _patientRepository
                    .CanDoctorAccessPatientAsync(patientId, callerUserId);

                if (!canAccess)
                {
                    throw new ForbiddenException(
                        "You are not authorized to view this patient's profile.");
                }
            }

            return MapToDto(patient);
        }

        private static PatientProfileDto MapToDto(Patient patient)
        {
            return new PatientProfileDto
            {
                PatientId = patient.PatientId,
                UserId = patient.UserId,
                FullName = patient.User?.FullName ?? string.Empty,
                Email = patient.User?.Email ?? string.Empty,
                PhoneNumber = patient.User?.PhoneNumber,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                MedicalHistory = patient.MedicalHistory,
                Allergies = patient.Allergies
            };
        }

        private static string? Normalize(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
