using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Dtos
{
    // Body of POST /api/v1/appointments/{id}/reject
    public class RejectAppointmentDto
    {
        [Required]
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;
    }
}