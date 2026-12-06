
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories
{
    public class DoctorRepository : IDoctorRepository
    {
        private readonly AppDbContext _dbContext;

        public DoctorRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Doctor?> GetByUserIdAsync(int userId)
        {
            return await _dbContext.Doctors
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.UserId == userId);
        }

        public async Task<Doctor?> GetByIdAsync(int doctorId)
        {
            return await _dbContext.Doctors
                .AsNoTracking()
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == doctorId);
        }
        public async Task<Doctor?> GetByIdForUpdateAsync(int doctorId)
        {
            return await _dbContext.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == doctorId);
        }

        public async Task<Doctor?> GetApprovedByIdAsync(int doctorId)
        {
            return await _dbContext.Doctors
                .AsNoTracking()
                .Include(d => d.User)
                .Include(d => d.Specialization)
                .FirstOrDefaultAsync(d => d.DoctorId == doctorId
                    && d.ApprovalStatus == DoctorApprovalStatus.Approved
                    && d.User.IsActive);
        }

        public async Task<IReadOnlyList<Doctor>> GetApprovedDoctorsAsync()
        {
            return await _dbContext.Doctors
                .AsNoTracking()
                .Include(d => d.User)
                .Include(d => d.Specialization)
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved
                    && d.User.IsActive)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Doctor>> GetAllDoctorsAsync()
        {
            return await _dbContext.Doctors
                .AsNoTracking()
                .Include(d => d.User)
                .Include(d => d.Specialization)
                .ToListAsync();
        }

        public async Task<bool> LicenseNumberExistsAsync(string licenseNumber)
        {
            return await _dbContext.Doctors
                .AsNoTracking()
                .AnyAsync(d => d.LicenseNumber == licenseNumber);
        }
    }
}
