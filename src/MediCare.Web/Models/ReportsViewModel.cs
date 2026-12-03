using MediCare.Web.Models.Api;

namespace MediCare.Web.Models;

public class ReportsViewModel
{
    public int Days { get; set; } = 30;
    public string? ErrorMessage { get; set; }
    public DashboardSummaryDto Summary { get; set; } = new();
    public List<ChartPointDto> ByStatus { get; set; } = new();
    public List<ChartPointDto> Daily { get; set; } = new();
    public List<ChartPointDto> DoctorsPerSpecialization { get; set; } = new();
    public List<TopDoctorDto> TopDoctors { get; set; } = new();
}