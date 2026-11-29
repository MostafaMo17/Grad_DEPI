namespace MediCare.Services.Interfaces
{
    public interface IAppointmentRepository
    {
        // True if the doctor has a Confirmed appointment 
        Task<bool> HasConfirmedOverlapAsync(int doctorId, DateTime fromUtc, DateTime toUtc);
    }
}