namespace MediCare.Services.Dtos
{
    // Body of POST /api/v1/appointments/{id}/reschedule
    public class RescheduleAppointmentDto
    {
        public DateTime NewStartDateTimeUtc { get; set; }
    }
}