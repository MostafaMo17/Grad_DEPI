namespace MediCare.Services.Dtos
{
    // Query string of GET /api/v1/admin/appointments
   
    public class AdminAppointmentQueryDto : AppointmentQueryDto
    {
        public int? DoctorId { get; set; }
        public int? PatientId { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)]
        public string? Search { get; set; }
    }
}