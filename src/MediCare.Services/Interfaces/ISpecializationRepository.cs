using MediCare.Services.Entities;

namespace MediCare.Services.Interfaces
{
    public interface ISpecializationRepository
    {
        Task<bool> ExistsAsync(int specializationId);

        Task<List<Specialization>> GetAllAsync();
    }
}