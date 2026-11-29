namespace MediCare.Services.Rules
{
    // Business numbers of the appointment rules
    public static class AppointmentRules
    {
        // Pending request expires if the doctor does not answer within this time
        public const int PendingResponseHours = 24;
    }
}