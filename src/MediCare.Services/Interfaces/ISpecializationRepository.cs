using MediCare.Services.Entities;

namespace MediCare.Services.Interfaces
{
    public interface ISpecializationRepository
    {
        Task<bool> ExistsAsync(int specializationId);

        // Returns the display name, or null when the specialization does not exist.
        Task<string?> GetNameAsync(int specializationId);

        // Ordered by name, for the public registration form.
        Task<List<Specialization>> GetAllAsync();
    }
}
