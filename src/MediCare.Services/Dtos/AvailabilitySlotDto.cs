namespace MediCare.Services.Dtos
{
    // One free slot, Times are UTC
    public class AvailabilitySlotDto
    {
        public DateTime StartDateTimeUtc { get; set; }
        public DateTime EndDateTimeUtc { get; set; }
    }
}