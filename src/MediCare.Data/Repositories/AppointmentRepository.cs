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
    }
}