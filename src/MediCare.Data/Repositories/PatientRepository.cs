using MediCare.Services.Entities;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories
{
    public class PatientRepository : IPatientRepository
    {
        private readonly AppDbContext _dbContext;

        public PatientRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Patient?> GetByUserIdAsync(int userId)
        {
            return await _dbContext.Patients
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<Patient?> GetByUserIdWithUserAsync(int userId)
        {
            return await _dbContext.Patients
                .AsNoTracking()
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<Patient?> GetByUserIdForUpdateAsync(int userId)
        {
            return await _dbContext.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<Patient?> GetByIdWithUserAsync(int patientId)
        {
            return await _dbContext.Patients
                .AsNoTracking()
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.PatientId == patientId);
        }

        public async Task<bool> CanDoctorAccessPatientAsync(int patientId, int doctorUserId)
        {
            return await _dbContext.Patients
                .AsNoTracking()
                .AnyAsync(p => p.PatientId == patientId
                    && p.Appointments.Any(a => a.Doctor.UserId == doctorUserId));
        }

        public async Task AddAsync(Patient patient)
        {
            await _dbContext.Patients.AddAsync(patient);
        }
    }
}
