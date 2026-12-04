namespace MediCare.Services.Dtos
{
    // Response of GET /api/v1/doctors/{doctorId}/availability
    public class AvailabilityDto
    {
        public int DoctorId { get; set; }
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public List<AvailabilitySlotDto> Slots { get; set; } = new List<AvailabilitySlotDto>();
    }
}