using System.Collections.Generic;
using MediCare.Web.Models.Api;

namespace MediCare.Web.Models;

// Everything the reports page shows.
public class ReportsPageViewModel
{
    public bool HasData { get; set; }
    public string? ErrorMessage { get; set; }

    public DashboardSummaryDto Summary { get; set; } = new();
    public List<ChartPointDto> AppointmentsByStatus { get; set; } = new();
    public List<ChartPointDto> DailyAppointments { get; set; } = new();
    public List<ChartPointDto> DoctorsPerSpecialization { get; set; } = new();
    public List<TopDoctorDto> TopDoctors { get; set; } = new();
}