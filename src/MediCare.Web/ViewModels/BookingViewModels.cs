using System.Globalization;
using MediCare.Web.Services;

namespace MediCare.Web.ViewModels;

// the calendar page
public class BookingSelectViewModel
{
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;

    // Today's date in Cairo 
    public string Today { get; set; } = string.Empty;
}

// The API checks everything again when the patient confirms
public class BookingFormViewModel
{
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public DateTimeOffset? StartUtc { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public string StartUtcText
    {
        get
        {
            if (!StartUtc.HasValue)
            {
                return string.Empty;
            }

            return StartUtc.Value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }
    }

    public string StartCairoText
    {
        get
        {
            if (!StartUtc.HasValue)
            {
                return string.Empty;
            }

            return CairoTime.Format(StartUtc.Value.UtcDateTime);
        }
    }
}
