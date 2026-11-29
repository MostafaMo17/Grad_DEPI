using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Services.Dtos;

namespace MediCare.Services.Interfaces
{
    public interface IReportService
    {
        Task<DashboardSummaryDto> GetSummaryAsync();
        Task<List<ChartPointDto>> GetAppointmentsByStatusAsync();
        Task<List<ChartPointDto>> GetDailyAppointmentsAsync(int days);
        Task<List<ChartPointDto>> GetDoctorsPerSpecializationAsync();
        Task<List<TopDoctorDto>> GetTopDoctorsAsync(int count);
    }
}