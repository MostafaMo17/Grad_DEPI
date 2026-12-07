using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MediCare.Services.Dtos;
using MediCare.Services.Enums;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories
{
    public class ReportRepository : IReportRepository
    {
        private readonly AppDbContext _dbContext;

        public ReportRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<DashboardSummaryDto> GetSummaryAsync(DateOnly today)
        {
            return new DashboardSummaryDto
            {
                TotalDoctors = await _dbContext.Doctors
                    .CountAsync(d => d.ApprovalStatus == DoctorApprovalStatus.Approved),
                TotalPatients = await _dbContext.Patients.CountAsync(),
                TotalAppointments = await _dbContext.Appointments.CountAsync(),
                TodayAppointments = await _dbContext.Appointments
                    .CountAsync(a => a.AppointmentDate == today)
            };
        }

        public async Task<List<ChartPointDto>> GetAppointmentsByStatusAsync()
        {
            var rows = await _dbContext.Appointments
                .AsNoTracking()
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            return rows
                .OrderBy(r => r.Status)
                .Select(r => new ChartPointDto { Label = r.Status.ToString(), Count = r.Count })
                .ToList();
        }

        public async Task<List<ChartPointDto>> GetDailyAppointmentsAsync(DateOnly fromDate, DateOnly toDate)
        {
            var rows = await _dbContext.Appointments
                .AsNoTracking()
                .Where(a => a.AppointmentDate >= fromDate && a.AppointmentDate <= toDate)
                .GroupBy(a => a.AppointmentDate)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToListAsync();

            return rows
                .OrderBy(r => r.Day)
                .Select(r => new ChartPointDto { Label = r.Day.ToString("yyyy-MM-dd"), Count = r.Count })
                .ToList();
        }

        public async Task<List<ChartPointDto>> GetDoctorsPerSpecializationAsync()
        {
            var rows = await _dbContext.Doctors
                .AsNoTracking()
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved)
                .GroupBy(d => d.Specialization.Name)
                .Select(g => new { Label = g.Key, Count = g.Count() })
                .ToListAsync();

            return rows
                .OrderByDescending(r => r.Count)
                .ThenBy(r => r.Label)
                .Select(r => new ChartPointDto { Label = r.Label, Count = r.Count })
                .ToList();
        }

        public async Task<List<TopDoctorDto>> GetTopDoctorsAsync(int count)
        {
            var counts = await _dbContext.Appointments
                .AsNoTracking()
                .Where(a => a.Status == AppointmentStatus.Completed)
                .GroupBy(a => a.DoctorId)
                .Select(g => new { DoctorId = g.Key, Count = g.Count() })
                .OrderByDescending(r => r.Count)
                .Take(count)
                .ToListAsync();

            if (counts.Count == 0)
            {
                return new List<TopDoctorDto>();
            }

            var ids = counts.Select(c => c.DoctorId).ToList();

            var doctors = await _dbContext.Doctors
                .AsNoTracking()
                .Where(d => ids.Contains(d.DoctorId))
                .Select(d => new
                {
                    d.DoctorId,
                    Name = d.User.FullName,
                    Specialization = d.Specialization.Name
                })
                .ToListAsync();

            return counts
                .Select(c =>
                {
                    var doctor = doctors.FirstOrDefault(d => d.DoctorId == c.DoctorId);
                    return new TopDoctorDto
                    {
                        DoctorId = c.DoctorId,
                        DoctorName = doctor == null ? "Unknown doctor" : doctor.Name,
                        Specialization = doctor == null ? "-" : doctor.Specialization,
                        CompletedAppointments = c.Count
                    };
                })
                .ToList();
        }
    }
}