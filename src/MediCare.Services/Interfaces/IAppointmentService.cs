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
       
        // Doctor decisions, Each one returns the updated appointment
        Task<AppointmentDto> ConfirmAsync(int userId, int appointmentId);
        Task<AppointmentDto> RejectAsync(int userId, int appointmentId, RejectAppointmentDto dto);
        Task<AppointmentDto> CompleteAsync(int userId, int appointmentId);
        Task<AppointmentDto> NoShowAsync(int userId, int appointmentId);

        // Admin: all appointments of the clinic (controller Admin role)
        Task<PagedResultDto<AppointmentDto>> GetAllAppointmentsAsync(AdminAppointmentQueryDto query);

        // Patient  or Admin (any time)
        Task<AppointmentDto> CancelAsync(int userId, string role, int appointmentId);

        // Patient moves their own appointment to another free slot
        Task<AppointmentDto> RescheduleAsync(int userId, int appointmentId, RescheduleAppointmentDto dto);

        //Return how many were cancelled
        Task<int> ExpirePendingAppointmentsAsync();
    }
}