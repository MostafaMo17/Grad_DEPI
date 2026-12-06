using MediCare.Services.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediCare.Data.Seeding
{
    public class SpecializationSeeder
    {
        private readonly AppDbContext _dbContext;
        private readonly ILogger<SpecializationSeeder> _logger;

        public SpecializationSeeder(AppDbContext dbContext, ILogger<SpecializationSeeder> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            var defaultNames = new List<string>
            {
                "Cardiology",
                "Pediatrics",
                "Dermatology",
                "General Medicine",
                "Orthopedics",
                "Neurology",
                "Ophthalmology",
                "Dentistry"
            };

            List<string> existingNames = await _dbContext.Specializations
                .Select(s => s.Name)
                .ToListAsync();

            var existingNameSet = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
            List<Specialization> missingSpecializations = defaultNames
                .Where(name => !existingNameSet.Contains(name))
                .Select(name => new Specialization { Name = name })
                .ToList();

            if (missingSpecializations.Count == 0)
            {
                _logger.LogInformation("All default specializations already exist. Skipping specialization seeding.");
                return;
            }

            _dbContext.Specializations.AddRange(missingSpecializations);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation(
                "Seeded {Count} missing specializations.",
                missingSpecializations.Count);
        }
    }
}
