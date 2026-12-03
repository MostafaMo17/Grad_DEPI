using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Services.Dtos;

namespace MediCare.Services.Interfaces
{
   
    public interface IReportRepository
    {
        Task<DashboardSummaryDto> GetSummaryAsync(DateOnly today);
        Task<List<ChartPointDto>> GetAppointmentsByStatusAsync();
        Task<List<ChartPointDto>> GetDailyAppointmentsAsync(DateOnly fromDate, DateOnly toDate);
        Task<List<ChartPointDto>> GetDoctorsPerSpecializationAsync();
        Task<List<TopDoctorDto>> GetTopDoctorsAsync(int count);
    }
}