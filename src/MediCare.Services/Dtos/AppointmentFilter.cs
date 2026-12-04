using MediCare.Services.Enums;

namespace MediCare.Services.Dtos
{
    // Used only between the service and the repository
    public class AppointmentFilter
    {
        public int? PatientId { get; set; }
        public int? DoctorId { get; set; }
        public AppointmentStatus? Status { get; set; }
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        public bool Ascending { get; set; }
        public string? Search { get; set; }
        public int? AppointmentId { get; set; }
    }
}