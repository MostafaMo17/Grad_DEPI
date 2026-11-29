using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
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
            return await BlockingAppointments(doctorId, fromUtc, toUtc, nowUtc, pendingCreatedAfterUtc, null)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<bool> HasBlockingOverlapAsync(
            int doctorId, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, DateTime pendingCreatedAfterUtc,
            int? excludeAppointmentId = null)
        {
            return await BlockingAppointments(
                doctorId, fromUtc, toUtc, nowUtc, pendingCreatedAfterUtc, excludeAppointmentId).AnyAsync();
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

        public async Task<Appointment?> GetByIdForUpdateAsync(int appointmentId)
        {
            return await _dbContext.Appointments
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.Doctor).ThenInclude(d => d.Specialization)
                .Include(a => a.Patient).ThenInclude(p => p.User)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);
        }

        public async Task UpdateAsync(Appointment appointment)
        {
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // The RowVersion changed: the doctor, the patient or the expiry job changed 
                throw new ConflictException("The appointment was changed by someone else. Please reload it and try again.");
            }
        }
        public async Task<int> CountAsync(AppointmentFilter filter)
        {
            return await ApplyFilter(filter).CountAsync();
        }

        public async Task<List<Appointment>> GetPageAsync(AppointmentFilter filter, int page, int pageSize)
        {
            IQueryable<Appointment> query = ApplyFilter(filter);

            if (filter.Ascending)
            {
                query = query.OrderBy(a => a.StartDateTimeUtc).ThenBy(a => a.AppointmentId);
            }
            else
            {
                query = query.OrderByDescending(a => a.StartDateTimeUtc).ThenByDescending(a => a.AppointmentId);
            }

            return await query
                .AsNoTracking()
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.Doctor).ThenInclude(d => d.Specialization)
                .Include(a => a.Patient).ThenInclude(p => p.User)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        // Counting and listing with same filter, so the total always matches the pages
        private IQueryable<Appointment> ApplyFilter(AppointmentFilter filter)
        {
            IQueryable<Appointment> query = _dbContext.Appointments;

            if (filter.PatientId.HasValue)
            {
                query = query.Where(a => a.PatientId == filter.PatientId.Value);
            }

            if (filter.DoctorId.HasValue)
            {
                query = query.Where(a => a.DoctorId == filter.DoctorId.Value);
            }

            if (filter.Status.HasValue)
            {
                query = query.Where(a => a.Status == filter.Status.Value);
            }

            if (filter.From.HasValue)
            {
                query = query.Where(a => a.AppointmentDate >= filter.From.Value);
            }

            if (filter.To.HasValue)
            {
                query = query.Where(a => a.AppointmentDate <= filter.To.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                string text = filter.Search.Trim();
                query = query.Where(a => a.Doctor.User.FullName.Contains(text)
                    || a.Patient.User.FullName.Contains(text));
            }

            return query;
        }

        // which appointments hold a doctor's time
        private IQueryable<Appointment> BlockingAppointments(
             int doctorId, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, DateTime pendingCreatedAfterUtc,
             int? excludeAppointmentId)
        {
            IQueryable<Appointment> query = _dbContext.Appointments.Where(a =>
                a.DoctorId == doctorId
                && a.StartDateTimeUtc < toUtc
                && a.EndDateTimeUtc > fromUtc
                && (a.Status == AppointmentStatus.Confirmed
                    || (a.Status == AppointmentStatus.Pending
                        && a.CreatedAtUtc > pendingCreatedAfterUtc
                        && a.StartDateTimeUtc > nowUtc)));

            if (excludeAppointmentId.HasValue)
            {
                query = query.Where(a => a.AppointmentId != excludeAppointmentId.Value);
            }

            return query;
        }
    }
}