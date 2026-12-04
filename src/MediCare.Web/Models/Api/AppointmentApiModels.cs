namespace MediCare.Web.Models.Api;

// The status(the API sends them as text)
public static class AppointmentStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
    public const string Completed = "Completed";
    public const string NoShow = "NoShow";
}

// One appointment API returns it, All times are UTC (the views convert them to Cairo time)
public class AppointmentDto
{
    public int AppointmentId { get; set; }

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string SpecializationName { get; set; } = string.Empty;
    public string? Location { get; set; }

    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public DateTime StartDateTimeUtc { get; set; }
    public DateTime EndDateTimeUtc { get; set; }

    public string Status { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public int? PatientAge { get; set; }
    public string? PatientAllergies { get; set; }

    // The API (24 hour rule), the MVC only shows or hides the buttons
    public bool CanCancel { get; set; }
    public bool CanReschedule { get; set; }
}

public class AvailabilitySlotDto
{
    public DateTime StartDateTimeUtc { get; set; }
    public DateTime EndDateTimeUtc { get; set; }
}

public class AvailabilityDto
{
    public int DoctorId { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public List<AvailabilitySlotDto> Slots { get; set; } = new List<AvailabilitySlotDto>();
}

// One Time Off (vacation) period, Dates are Cairo calendar dates
public class DoctorVacationDto
{
    public int VacationId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Reason { get; set; }
}