using MediCare.Services.Enums;

namespace MediCare.Services.Dtos
{
    // One appointment API return it
    public class AppointmentDto
    {
        public int AppointmentId { get; set; }

        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string SpecializationName { get; set; } = string.Empty;
        public string? Location { get; set; }

        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;

        public DateTime StartDateTimeUtc { get; set; }
        public DateTime EndDateTimeUtc { get; set; }

        public AppointmentStatus Status { get; set; }
        public string? Reason { get; set; }
        public string? Notes { get; set; }
        public string? RejectionReason { get; set; }
        public DateTime CreatedAtUtc { get; set; }

        // Only filled for the assigned doctor in the detail view 
        public int? PatientAge { get; set; }
        public string? PatientAllergies { get; set; }

        // Calculated by the server , the MVC never repeats the 24 hour rule
        public bool CanCancel { get; set; }
        public bool CanReschedule { get; set; }
    }
}