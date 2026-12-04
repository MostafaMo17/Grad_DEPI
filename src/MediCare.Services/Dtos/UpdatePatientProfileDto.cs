using MediCare.Services.Enums;
using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Dtos
{
    public class UpdatePatientProfileDto
    {
        [Required]
        public DateOnly DateOfBirth { get; set; }

        [Required]
        public Gender Gender { get; set; }

        [MaxLength(1000)]
        public string? MedicalHistory { get; set; }

        [MaxLength(500)]
        public string? Allergies { get; set; }
    }
}