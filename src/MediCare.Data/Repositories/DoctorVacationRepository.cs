using MediCare.Services.Entities;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories
{
    public class DoctorVacationRepository : IDoctorVacationRepository
    {
        private readonly AppDbContext _dbContext;

        public DoctorVacationRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<DoctorVacation>> GetByDoctorIdAsync(int doctorId)
        {
            return await _dbContext.DoctorVacations
                .AsNoTracking()
                .Where(v => v.DoctorId == doctorId)
                .OrderBy(v => v.StartDate)
                .ThenBy(v => v.VacationId)
                .ToListAsync();
        }

        public async Task<List<DoctorVacation>> GetOverlappingAsync(int doctorId, DateOnly from, DateOnly to)
        {
            return await _dbContext.DoctorVacations
                .AsNoTracking()
                .Where(v => v.DoctorId == doctorId && v.StartDate <= to && v.EndDate >= from)
                .ToListAsync();
        }

        // Tracked: the service changes it and then calls UpdateAsync
        public async Task<DoctorVacation?> GetByIdAsync(int vacationId, int doctorId)
        {
            return await _dbContext.DoctorVacations
                .FirstOrDefaultAsync(v => v.VacationId == vacationId && v.DoctorId == doctorId);
        }

        public async Task AddAsync(DoctorVacation vacation)
        {
            _dbContext.DoctorVacations.Add(vacation);
            await _dbContext.SaveChangesAsync();
        }

        public async Task UpdateAsync(DoctorVacation vacation)
        {
            _dbContext.DoctorVacations.Update(vacation);
            await _dbContext.SaveChangesAsync();
        }

        public async Task DeleteAsync(DoctorVacation vacation)
        {
            _dbContext.DoctorVacations.Remove(vacation);
            await _dbContext.SaveChangesAsync();
        }
    }
}