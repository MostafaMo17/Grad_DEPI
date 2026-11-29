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
            int doctorId, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, DateTime pendingCreatedAfterUtc)
        {
            return await BlockingAppointments(doctorId, fromUtc, toUtc, nowUtc, pendingCreatedAfterUtc)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<bool> HasBlockingOverlapAsync(
            int doctorId, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, DateTime pendingCreatedAfterUtc)
        {
            return await BlockingAppointments(doctorId, fromUtc, toUtc, nowUtc, pendingCreatedAfterUtc).AnyAsync();
        }

        public async Task AddAsync(Appointment appointment)
        {
            _dbContext.Appointments.Add(appointment);
            await _dbContext.SaveChangesAsync();
        }

        public async Task<Appointment?> GetByIdWithDetailsAsync(int appointmentId)
        {
            return await _dbContext.Appointments
                .AsNoTracking()
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.Doctor).ThenInclude(d => d.Specialization)
                .Include(a => a.Patient).ThenInclude(p => p.User)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);
        }

        // which appointments hold a doctor's time
        private IQueryable<Appointment> BlockingAppointments(
            int doctorId, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, DateTime pendingCreatedAfterUtc)
        {
            return _dbContext.Appointments.Where(a =>
                a.DoctorId == doctorId
                && a.StartDateTimeUtc < toUtc
                && a.EndDateTimeUtc > fromUtc
                && (a.Status == AppointmentStatus.Confirmed
                    || (a.Status == AppointmentStatus.Pending
                        && a.CreatedAtUtc > pendingCreatedAfterUtc
                        && a.StartDateTimeUtc > nowUtc)));
        }
    }
}