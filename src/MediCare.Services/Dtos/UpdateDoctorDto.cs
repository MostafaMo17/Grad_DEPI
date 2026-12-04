using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Dtos
{
    public class UpdateDoctorDto
    {
        [Required]
        [MaxLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;

        [Range(0, 99999999.99)]
        public decimal ConsultationFee { get; set; }

        [MaxLength(500)]
        public string? ProfileImage { get; set; }

        [MaxLength(1000)]
        public string? Bio { get; set; }

        [MaxLength(200)]
        public string? Location { get; set; }
    }
}