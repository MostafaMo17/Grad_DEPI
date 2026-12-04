namespace MediCare.Services.Time
{
    public static class CairoTime
    {
        private static readonly TimeZoneInfo CairoZone = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo");

        // UTC date-time -> Cairo local date-time
        public static DateTime FromUtc(DateTime utc)
        {
            DateTime utcValue = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(utcValue, CairoZone);
        }

        public static DateOnly DateFromUtc(DateTime utc)
        {
            return DateOnly.FromDateTime(FromUtc(utc));
        }

        
        public static DateOnly Today()
        {
            return DateFromUtc(DateTime.UtcNow);
        }

        // Cairo local date + time -> UTC
        public static DateTime ToUtc(DateOnly date, TimeOnly time)
        {
            DateTime local = date.ToDateTime(time, DateTimeKind.Unspecified);

         
            if (CairoZone.IsInvalidTime(local))
            {
                local = local.AddHours(1);
            }

            return TimeZoneInfo.ConvertTimeToUtc(local, CairoZone);
        }

        // 00:00 Cairo of this date, expressed in UTC
        public static DateTime StartOfDayUtc(DateOnly date)
        {
            return ToUtc(date, TimeOnly.MinValue);
        }
    }
}