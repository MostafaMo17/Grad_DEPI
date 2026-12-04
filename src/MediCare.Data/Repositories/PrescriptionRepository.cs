using MediCare.Services.Entities;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories
{
    public class PrescriptionRepository : IPrescriptionRepository
    {
        private readonly AppDbContext _dbContext;

        public PrescriptionRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<int> GetNextVersionNumberAsync(int medicalRecordId)
        {
            int? maxVersion = await _dbContext.Prescriptions
                .Where(p => p.MedicalRecordId == medicalRecordId)
                .MaxAsync(p => (int?)p.VersionNumber);

            return (maxVersion ?? 0) + 1;
        }

        public async Task<int?> GetMaxVersionNumberAsync(int medicalRecordId)
        {
            return await _dbContext.Prescriptions
                .AsNoTracking()
                .Where(p => p.MedicalRecordId == medicalRecordId)
                .MaxAsync(p => (int?)p.VersionNumber);
        }

        public async Task<IReadOnlyList<Prescription>> GetByMedicalRecordIdAsync(int medicalRecordId)
        {
            return await _dbContext.Prescriptions
                .AsNoTracking()
                .Include(p => p.PrescriptionItems)
                .Where(p => p.MedicalRecordId == medicalRecordId)
                .OrderByDescending(p => p.VersionNumber)
                .ToListAsync();
        }

        public async Task<Prescription?> GetCurrentByMedicalRecordIdAsync(int medicalRecordId)
        {
            return await _dbContext.Prescriptions
                .AsNoTracking()
                .Include(p => p.PrescriptionItems)
                .Where(p => p.MedicalRecordId == medicalRecordId)
                .OrderByDescending(p => p.VersionNumber)
                .FirstOrDefaultAsync();
        }

        public async Task<Prescription?> GetByIdAsync(int prescriptionId)
        {
            return await _dbContext.Prescriptions
                .AsNoTracking()
                .Include(p => p.PrescriptionItems)
                .Include(p => p.MedicalRecord)
                    .ThenInclude(m => m.Appointment)
                        .ThenInclude(a => a.Patient)
                            .ThenInclude(pt => pt.User)
                .Include(p => p.MedicalRecord)
                    .ThenInclude(m => m.Appointment)
                        .ThenInclude(a => a.Doctor)
                            .ThenInclude(d => d.User)
                .FirstOrDefaultAsync(p => p.PrescriptionId == prescriptionId);
        }

        public async Task AddAsync(Prescription prescription)
        {
            await _dbContext.Prescriptions.AddAsync(prescription);
        }
    }
}
