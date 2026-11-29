using MediCare.Services.Enums;

namespace MediCare.Services.Rules
{
    // Business numbers of the appointment rules
    public static class AppointmentRules
    {
        // Pending request expires if the doctor does not answer within this time
        public const int PendingResponseHours = 24;

        //the patient must cancel or reschedule before this Hours
        public const int PatientChangeNoticeHours = 24;

        public static bool PatientCanChange(AppointmentStatus status, DateTime startUtc, DateTime nowUtc)
        {
            if (status != AppointmentStatus.Pending && status != AppointmentStatus.Confirmed)
            {
                return false;
            }

            TimeSpan remaining = startUtc - nowUtc;
            return remaining > TimeSpan.FromHours(PatientChangeNoticeHours);
        }
    }
}