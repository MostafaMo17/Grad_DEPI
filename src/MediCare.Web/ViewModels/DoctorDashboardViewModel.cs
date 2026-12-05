using System;
using System.Collections.Generic;
using MediCare.Web.Models.Api;

namespace MediCare.Web.ViewModels;

// The doctor dashboard: today's list, the requests waiting, the week and the last records.
public class DoctorDashboardViewModel
{
    public List<AppointmentDto> TodayAppointments { get; set; } = new List<AppointmentDto>();

    public List<AppointmentDto> PendingRequests { get; set; } = new List<AppointmentDto>();

    public List<DoctorWeekDay> Week { get; set; } = new List<DoctorWeekDay>();

    public List<MedicalRecordApiDto> RecentRecords { get; set; } = new List<MedicalRecordApiDto>();

    public int TodayCount { get; set; }

    public int PendingCount { get; set; }

    public int WeekTotal { get; set; }

    public int WeekPatientCount { get; set; }

    public int MonthCompletedCount { get; set; }

    public string BusiestDay { get; set; } = string.Empty;

    public string ClinicHours { get; set; } = "Not set yet";

    public string NextTimeOff { get; set; } = "None booked";

    public string? ErrorMessage { get; set; }
}

// One column of the week chart.
public class DoctorWeekDay
{
    public string Label { get; set; } = string.Empty;

    public int Count { get; set; }

    public int Percent { get; set; }

    public bool IsToday { get; set; }
}