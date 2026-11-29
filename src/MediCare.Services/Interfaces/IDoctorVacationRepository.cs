using MediCare.Services.Entities;

namespace MediCare.Services.Interfaces
{
    public interface IDoctorVacationRepository
    {
        // All vacations of one doctor, oldest first
        Task<List<DoctorVacation>> GetByDoctorIdAsync(int doctorId);

        // null if the vacation not exist or to another doctor
        Task<DoctorVacation?> GetByIdAsync(int vacationId, int doctorId);

        Task AddAsync(DoctorVacation vacation);
        Task UpdateAsync(DoctorVacation vacation);
        Task DeleteAsync(DoctorVacation vacation);

        // Vacations that touch the date range 
        Task<List<DoctorVacation>> GetOverlappingAsync(int doctorId, DateOnly from, DateOnly to);
    }
}