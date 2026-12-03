using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Dtos
{
    public class CreatePrescriptionDto
    {
        [Required]
        public int MedicalRecordId { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }

        [Required]
        [MinLength(1)]
        public List<PrescriptionItemDto> Items { get; set; } = new();
    }
}