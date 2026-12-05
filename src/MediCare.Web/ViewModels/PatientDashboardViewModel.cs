using System;
using System.Collections.Generic;
using MediCare.Web.Models.Api;

namespace MediCare.Web.ViewModels;

// The patient dashboard: the next visit, the counters, the appointments,
// the care team and the latest records and prescriptions.
public class PatientDashboardViewModel
{
    public AppointmentDto? NextAppointment { get; set; }

    public List<AppointmentDto> Upcoming { get; set; } = new List<AppointmentDto>();

    public List<AppointmentDto> Recent { get; set; } = new List<AppointmentDto>();

    public List<PatientCareMember> CareTeam { get; set; } = new List<PatientCareMember>();

    public List<MedicalRecordApiDto> RecentRecords { get; set; } = new List<MedicalRecordApiDto>();

    public List<PatientPrescriptionRow> RecentPrescriptions { get; set; } = new List<PatientPrescriptionRow>();

    public int UpcomingCount { get; set; }

    public int CompletedCount { get; set; }

    public int RecordCount { get; set; }

    public int PrescriptionCount { get; set; }

    public string? ErrorMessage { get; set; }
}

// One doctor the patient has already had a completed visit with.
public class PatientCareMember
{
    public int DoctorId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Specialization { get; set; } = string.Empty;

    public DateTime LastVisitUtc { get; set; }
}

// One row in the "recent prescriptions" list.
public class PatientPrescriptionRow
{
    public int MedicalRecordId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string DoctorName { get; set; } = string.Empty;

    public DateTime IssuedAtUtc { get; set; }

    public int ItemCount { get; set; }
}
