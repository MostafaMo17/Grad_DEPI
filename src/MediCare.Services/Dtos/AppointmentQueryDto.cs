using MediCare.Services.Enums;

namespace MediCare.Services.Dtos
{
    // Query string of GET /api/v1/appointments/me
    // From / To are Cairo calendar dates
    public class AppointmentQueryDto
    {
        public AppointmentStatus? Status { get; set; }
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }

        // false = newest first, true = oldest first
        public bool Ascending { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}