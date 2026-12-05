using System;


namespace MediCare.Services.Dtos
{
    public class NotificationDto
    {
        public int NotificationId { get; set; }

        // The event name (AppointmentBooked) 
        public string Type { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;

        // Optional relative URL the client can open (for example the admin review page).
        public string? Link { get; set; }

        public bool IsRead { get; set; }

        // UTC time, The client shows it in Cairo time
        public DateTime CreatedAtUtc { get; set; }
    }
}
