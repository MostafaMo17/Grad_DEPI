using MediCare.Services.Dtos;

namespace MediCare.Services.Interfaces
{
    public interface IAvailabilityService
    {
        // from / to are Cairo calendar dates 
        Task<AvailabilityDto> GetAvailabilityAsync(int doctorId, DateOnly from, DateOnly to);

        Task<AvailabilitySlotDto?> FindScheduledSlotAsync(int doctorId, DateTime startUtc);

    }
}