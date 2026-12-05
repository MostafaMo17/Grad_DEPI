using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Dtos
{
    public class ResetPasswordDto
    {
        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        // The token from the email link, exactly as Identity created it
        [Required]
        [StringLength(2048)]
        public string Token { get; set; } = string.Empty;

        // Identity checks the password rules
        [Required]
        [StringLength(128)]
        public string NewPassword { get; set; } = string.Empty;
    }
}