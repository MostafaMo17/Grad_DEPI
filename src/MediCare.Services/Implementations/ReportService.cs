using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Services.Common;
using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations
{
    public class ReportService : IReportService
    {
        private readonly IReportRepository _reportRepository;

        public ReportService(IReportRepository reportRepository)
        {
            _reportRepository = reportRepository;
        }

        public Task<DashboardSummaryDto> GetSummaryAsync()
        {
            return _reportRepository.GetSummaryAsync(AppTime.Today);
        }

        public Task<List<ChartPointDto>> GetAppointmentsByStatusAsync()
        {
            return _reportRepository.GetAppointmentsByStatusAsync();
        }

        // One point per day, including days with no appointments (count 0),
        // so the line chart has no gaps.
        public async Task<List<ChartPointDto>> GetDailyAppointmentsAsync(int days)
        {
            if (days < 1 || days > 365)
            {
                days = 30;
            }

            DateOnly today = AppTime.Today;
            DateOnly fromDate = today.AddDays(-(days - 1));

            List<ChartPointDto> saved = await _reportRepository.GetDailyAppointmentsAsync(fromDate, today);

            var countByDay = new Dictionary<DateOnly, int>();
            foreach (ChartPointDto point in saved)
            {
                if (DateOnly.TryParse(point.Label, out DateOnly day))
                {
                    countByDay[day] = point.Count;
                }
            }

            var result = new List<ChartPointDto>();
            for (int i = 0; i < days; i++)
            {
                DateOnly day = fromDate.AddDays(i);
                result.Add(new ChartPointDto
                {
                    Label = day.ToString("yyyy-MM-dd"),
                    Count = countByDay.TryGetValue(day, out int count) ? count : 0
                });
            }

            return result;
        }

        public Task<List<ChartPointDto>> GetDoctorsPerSpecializationAsync()
        {
            return _reportRepository.GetDoctorsPerSpecializationAsync();
        }

        public async Task<List<TopDoctorDto>> GetTopDoctorsAsync(int count)
        {
            if (count < 1 || count > 50)
            {
                count = 5;
            }

            return await _reportRepository.GetTopDoctorsAsync(count);
        }
    }
}