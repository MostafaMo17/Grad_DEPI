using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.ViewModels;

public class ForgotPasswordViewModel
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

   
    public bool Sent { get; set; }
}