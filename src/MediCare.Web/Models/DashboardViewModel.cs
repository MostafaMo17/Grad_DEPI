using MediCare.Web.Models.Api;

namespace MediCare.Web.Models;

// Everything the admin dashboard shows, in one object.
public class DashboardViewModel
{
    // 7, 30 or 90: the period of the "appointments per day" chart.
    public int Days { get; set; } = 30;

    // Filled only when the API answered with an error we want to show.
    public string? ErrorMessage { get; set; }

    public DashboardSummaryDto Summary { get; set; } = new();

    public List<ChartPointDto> ByStatus { get; set; } = new();

    public List<ChartPointDto> Daily { get; set; } = new();

    public List<ChartPointDto> DoctorsPerSpecialization { get; set; } = new();

    public List<TopDoctorDto> TopDoctors { get; set; } = new();

    // Doctors who registered and are waiting for a decision.
    public List<DoctorListItemDto> PendingDoctors { get; set; } = new();

    public int PendingDoctorCount { get; set; }

    // The clinic's list for today, in Cairo time.
    public List<AppointmentDto> TodayAppointments { get; set; } = new();
}
