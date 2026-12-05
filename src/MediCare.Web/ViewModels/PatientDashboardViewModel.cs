using MediCare.Web.Models.Api;

namespace MediCare.Web.ViewModels;

// Everything the patient home page shows, built from the API answers.
public class PatientDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string Greeting { get; set; } = string.Empty;
    public string TodayText { get; set; } = string.Empty;

    // "in 5 days", "Tomorrow" or "Today" (null when there is no next visit).
    public string? NextVisitText { get; set; }
    public int? DaysUntilNextVisit { get; set; }
    public AppointmentDto? NextVisit { get; set; }

    // The next three visits, filled with recent visits when there are fewer than three.
    public List<AppointmentDto> RecentAppointments { get; set; } = new();

    // Doctors the patient has already seen, newest first.
    public List<CareTeamMemberViewModel> CareTeam { get; set; } = new();

    public List<PrescriptionSummaryViewModel> RecentPrescriptions { get; set; } = new();
    public List<MedicalRecordApiDto> RecentRecords { get; set; } = new();

    public int UpcomingCount { get; set; }
    public int CompletedCount { get; set; }
    public int PrescriptionCount { get; set; }
    public int RecordCount { get; set; }

    // The bell badge is optional: it stays 0 when the API cannot give the count.
    public int UnreadNotifications { get; set; }

    public string? LoadError { get; set; }
}

public class CareTeamMemberViewModel
{
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public DateTime LastVisitUtc { get; set; }
}

public class PrescriptionSummaryViewModel
{
    public int PrescriptionId { get; set; }
    public int MedicalRecordId { get; set; }
    public string MedicationNames { get; set; } = string.Empty;
    public int MedicationCount { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DateTime IssuedAtUtc { get; set; }
}
