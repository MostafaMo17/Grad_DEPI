using MediCare.Services.Dtos;

namespace MediCare.Services.Interfaces
{
    public interface IAppointmentService
    {
        // Patient books a slot, The new appointment starts as Pending
        Task<AppointmentDto> CreateAsync(int userId, CreateAppointmentDto dto);
      
        Task<PagedResultDto<AppointmentDto>> GetPatientAppointmentsAsync(int userId, AppointmentQueryDto query);

        Task<PagedResultDto<AppointmentDto>> GetDoctorAppointmentsAsync(int userId, AppointmentQueryDto query);

        Task<AppointmentDto> GetByIdAsync(int userId, string role, int appointmentId);
    }
}