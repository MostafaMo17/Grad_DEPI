using MediCare.Services.Entities;

namespace MediCare.Services.Interfaces
{
    public interface ISpecializationService
    {
        Task<List<Specialization>> GetAllAsync();
    }
}