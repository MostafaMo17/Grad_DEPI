using MediCare.Services.Entities;
using MediCare.Services.Dtos;
using MediCare.Services.Entities;

namespace MediCare.Services.Interfaces
{
    public interface IAppointmentRepository
    {
        // True if the doctor has a Confirmed appointment 
        Task<bool> HasConfirmedOverlapAsync(int doctorId, DateTime fromUtc, DateTime toUtc);


        // Appointments that still occupy the doctor time ,every Confirmed one, plus every Pending one that has not expired yet 
        Task<List<Appointment>> GetBlockingAsync(
              int doctorId,
              DateTime fromUtc,
              DateTime toUtc,
              DateTime nowUtc,
              DateTime pendingCreatedAfterUtc);


        Task<bool> HasBlockingOverlapAsync(
            int doctorId, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, DateTime pendingCreatedAfterUtc,
            int? excludeAppointmentId = null);
        Task AddAsync(Appointment appointment);

        // One appointment with doctor, specialization and patient names loaded (read only)
        Task<Appointment?> GetByIdWithDetailsAsync(int appointmentId);

        // Lists with paging, The names are loaded (read only)
        Task<List<Appointment>> GetPageAsync(AppointmentFilter filter, int page, int pageSize);
        Task<int> CountAsync(AppointmentFilter filter);

        Task<Appointment?> GetByIdForUpdateAsync(int appointmentId);

        // Saves a change of an appointment loaded by GetByIdForUpdateAsync
        // Throws ConflictException (409) if someone else changed it first (RowVersion)
        Task UpdateAsync(Appointment appointment);

        // Pending appointments in this scope that are past their expiry 
        Task<List<Appointment>> GetExpiredPendingAsync(
            AppointmentFilter scope, DateTime nowUtc, DateTime createdAtOrBeforeUtc, int maxCount);

        // Cancels ONE appointment
        Task<bool> TryCancelExpiredAsync(int appointmentId, DateTime nowUtc, DateTime createdAtOrBeforeUtc);
    }
}