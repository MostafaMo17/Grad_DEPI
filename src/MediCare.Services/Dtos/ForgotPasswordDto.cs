using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Dtos
{
    public class ForgotPasswordDto
    {
        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }
}