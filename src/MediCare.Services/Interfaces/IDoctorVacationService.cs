using MediCare.Services.Dtos;

namespace MediCare.Services.Interfaces
{
    public interface IDoctorVacationService
    {
        Task<List<DoctorVacationDto>> GetMyVacationsAsync(int userId);
        Task<DoctorVacationDto> CreateAsync(int userId, SaveDoctorVacationDto dto);
        Task<DoctorVacationDto> UpdateAsync(int userId, int vacationId, SaveDoctorVacationDto dto);
        Task DeleteAsync(int userId, int vacationId);
    }
}