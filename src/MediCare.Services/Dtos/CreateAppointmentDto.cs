using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Dtos
{
    // Body of POST /api/v1/appointments
    // The client does not send the end time, the server takes it from the doctor's slot length
    public class CreateAppointmentDto
    {
        public int DoctorId { get; set; }

        //UTC and end with Z
        public DateTime StartDateTimeUtc { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}