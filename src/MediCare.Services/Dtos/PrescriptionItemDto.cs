using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Dtos
{
    public class PrescriptionItemDto
    {
        public int PrescriptionItemId { get; set; }

        [Required]
        [MaxLength(150)]
        public string MedicationName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Dose { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Frequency { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Duration { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Instructions { get; set; }
    }
}