using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MediCare.Services.Dtos;

namespace MediCare.Services.Common
{
    // tine ---> cairo "Today"
    public static class AppTime
    {
        private static readonly TimeZoneInfo ClinicTimeZone = ResolveClinicTimeZone();

        public static DateOnly Today =>
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ClinicTimeZone));

        private static TimeZoneInfo ResolveClinicTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
            }
        }
    }
}