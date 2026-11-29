using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories
{
    public class AppointmentRepository : IAppointmentRepository
    {
        private readonly AppDbContext _dbContext;

        public AppointmentRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<bool> HasConfirmedOverlapAsync(int doctorId, DateTime fromUtc, DateTime toUtc)
        {
            return await _dbContext.Appointments.AnyAsync(a =>
                a.DoctorId == doctorId
                && a.Status == AppointmentStatus.Confirmed
                && a.StartDateTimeUtc < toUtc
                && a.EndDateTimeUtc > fromUtc);
        }

        public async Task<List<Appointment>> GetBlockingAsync(
            int doctorId,
            DateTime fromUtc,
            DateTime toUtc,
            DateTime nowUtc,
            DateTime pendingCreatedAfterUtc)
        {
            // A Pending request still holds the slot only while the doctor can answer it
            return await _dbContext.Appointments
                .AsNoTracking()
                .Where(a => a.DoctorId == doctorId
                    && a.StartDateTimeUtc < toUtc
                    && a.EndDateTimeUtc > fromUtc
                    && (a.Status == AppointmentStatus.Confirmed
                        || (a.Status == AppointmentStatus.Pending
                            && a.CreatedAtUtc > pendingCreatedAfterUtc
                            && a.StartDateTimeUtc > nowUtc)))
                .ToListAsync();
        }
    }
}