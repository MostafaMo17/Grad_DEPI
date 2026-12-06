using MediCare.Services.Entities;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories
{
    public class SpecializationRepository : ISpecializationRepository
    {
        private readonly AppDbContext _dbContext;

        public SpecializationRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<bool> ExistsAsync(int specializationId)
        {
            return await _dbContext.Specializations.AnyAsync(s => s.SpecializationId == specializationId);
        }

        public async Task<string?> GetNameAsync(int specializationId)
        {
            return await _dbContext.Specializations
                .AsNoTracking()
                .Where(s => s.SpecializationId == specializationId)
                .Select(s => s.Name)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Specialization>> GetAllAsync()
        {
            return await _dbContext.Specializations
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();
        }
    }
}
