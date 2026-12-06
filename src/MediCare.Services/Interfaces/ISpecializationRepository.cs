using MediCare.Services.Entities;

namespace MediCare.Services.Interfaces
{
    public interface ISpecializationRepository
    {
        Task<bool> ExistsAsync(int specializationId);

        // Returns the display name, or null when the specialization does not exist.
        Task<string?> GetNameAsync(int specializationId);

        Task<List<Specialization>> GetAllAsync();
    }
}