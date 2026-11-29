using MediCare.Services.Dtos;

namespace MediCare.Services.Interfaces
{
    public interface IAppointmentService
    {
        // Patient books a slot, The new appointment starts as Pending
        Task<AppointmentDto> CreateAsync(int userId, CreateAppointmentDto dto);
    }
}