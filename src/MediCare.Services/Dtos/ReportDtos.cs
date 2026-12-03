using System.Collections.Generic;

namespace MediCare.Services.Dtos
{
    public class DashboardSummaryDto
    {
        public int TotalDoctors { get; set; }
        public int TotalPatients { get; set; }
        public int TotalAppointments { get; set; }
        public int TodayAppointments { get; set; }
    }

    // One point on any chart (one bar, or one dot on the line).
    public class ChartPointDto
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
    }
    public class TopDoctorDto
    {
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public int CompletedAppointments { get; set; }
    }
}