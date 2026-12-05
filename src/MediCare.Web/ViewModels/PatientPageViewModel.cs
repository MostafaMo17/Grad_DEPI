using MediCare.Web.Models.Api;

namespace MediCare.Web.ViewModels;

// The patient dashboard: greeting, next visit, counters, appointments,
// care team and the latest records and prescriptions.
public class PatientPageViewModel
{
    public string FullName { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string Greeting { get; set; } = string.Empty;

    public string TodayText { get; set; } = string.Empty;

    public string? LoadError { get; set; }

    public int UnreadNotifications { get; set; }

    public AppointmentDto? NextVisit { get; set; }

    public int? DaysUntilNextVisit { get; set; }

    public string NextVisitText { get; set; } = string.Empty;

    public List<AppointmentDto> RecentAppointments { get; set; } = new List<AppointmentDto>();

    public List<CareTeamMemberViewModel> CareTeam { get; set; } = new List<CareTeamMemberViewModel>();

    public List<MedicalRecordApiDto> RecentRecords { get; set; } = new List<MedicalRecordApiDto>();

    public List<PrescriptionSummaryViewModel> RecentPrescriptions { get; set; } = new List<PrescriptionSummaryViewModel>();

    public int UpcomingCount { get; set; }

    public int CompletedCount { get; set; }

    public int RecordCount { get; set; }

    public int PrescriptionCount { get; set; }
}

// One doctor the patient has already had a completed visit with.
public class CareTeamMemberViewModel
{
    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = string.Empty;

    public string Specialization { get; set; } = string.Empty;

    public DateTime LastVisitUtc { get; set; }
}

// One row in the "recent prescriptions" list.
public class PrescriptionSummaryViewModel
{
    public int PrescriptionId { get; set; }

    public int MedicalRecordId { get; set; }

    public string DoctorName { get; set; } = string.Empty;

    public DateTime IssuedAtUtc { get; set; }

    public int MedicationCount { get; set; }

    public string MedicationNames { get; set; } = string.Empty;
}
