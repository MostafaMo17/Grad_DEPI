using MediCare.Services.Enums;

namespace MediCare.Services.Dtos
{
    public class PatientProfileDto
    {
        public int PatientId { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public Gender Gender { get; set; }
        public string? MedicalHistory { get; set; }
        public string? Allergies { get; set; }
    }
}