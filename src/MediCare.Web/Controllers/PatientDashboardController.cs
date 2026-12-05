using System.Globalization;
using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// The patient's home page: next visit, numbers, recent appointments, care team,
// prescriptions and records. All data comes from the API through the web clients.
[Authorize(Roles = AppRoles.Patient)]
public class PatientDashboardController : Controller
{
    // The API allows at most 100 rows per page, which is enough for one patient.
    private const int ListPageSize = 100;

    private readonly AppointmentApiClient _appointmentClient;
    private readonly MedicalRecordApiClient _medicalRecordClient;
    private readonly IMediCareApiClient _apiClient;

    public PatientDashboardController(
        AppointmentApiClient appointmentClient,
        MedicalRecordApiClient medicalRecordClient,
        IMediCareApiClient apiClient)
    {
        _appointmentClient = appointmentClient;
        _medicalRecordClient = medicalRecordClient;
        _apiClient = apiClient;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        PatientDashboardViewModel model = new PatientDashboardViewModel();

        string fullName = User.Identity?.Name ?? "Patient";
        model.FullName = fullName;
        model.FirstName = FirstWord(fullName);

        DateTime nowCairo = CairoTime.FromUtc(DateTime.UtcNow);
        model.Greeting = GreetingFor(nowCairo.Hour);
        model.TodayText = nowCairo.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);

        List<AppointmentDto> appointments = new List<AppointmentDto>();
        try
        {
            PagedResultDto<AppointmentDto> result = await _appointmentClient.GetMyAppointmentsAsync(
                null, null, null, false, 1, ListPageSize);
            appointments = result.Items;
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            model.LoadError = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            model.LoadError = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        List<MedicalRecordApiDto> records = new List<MedicalRecordApiDto>();
        try
        {
            records = await _medicalRecordClient.GetMineAsync();
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            model.LoadError ??= AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            model.LoadError ??= "Cannot reach the API. Make sure MediCare.API is running.";
        }

        try
        {
            model.UnreadNotifications = await _apiClient.GetUnreadCountAsync();
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            // The badge is optional; the page still works without it.
        }
        catch (HttpRequestException)
        {
            // The badge is optional; the page still works without it.
        }

        FillAppointments(model, appointments);
        FillRecordsAndPrescriptions(model, records);

        if (TempData["AppointmentSuccess"] is string success)
        {
            ViewBag.AppointmentSuccess = success;
        }

        if (TempData["AppointmentError"] is string error)
        {
            ViewBag.AppointmentError = error;
        }

        return View(model);
    }

    private static void FillAppointments(PatientDashboardViewModel model, List<AppointmentDto> appointments)
    {
        DateTime nowUtc = DateTime.UtcNow;
        DateOnly todayCairo = CairoTime.Today();

        // Upcoming = requests that are still waiting (Pending) or approved (Confirmed).
        List<AppointmentDto> upcoming = appointments
            .Where(a => (a.Status == AppointmentStatuses.Confirmed || a.Status == AppointmentStatuses.Pending)
                && a.StartDateTimeUtc > nowUtc)
            .OrderBy(a => a.StartDateTimeUtc)
            .ToList();

        model.UpcomingCount = upcoming.Count;
        model.CompletedCount = appointments.Count(a => a.Status == AppointmentStatuses.Completed);

        model.NextVisit = upcoming.FirstOrDefault();
        if (model.NextVisit != null)
        {
            DateOnly visitDate = CairoTime.DateOf(model.NextVisit.StartDateTimeUtc);
            int days = visitDate.DayNumber - todayCairo.DayNumber;

            model.DaysUntilNextVisit = days;
            model.NextVisitText = days <= 0
                ? "Today"
                : days == 1
                    ? "Tomorrow"
                    : "in " + days + " days";
        }

        // The card shows the next three; if there are fewer, recent visits fill the gap.
        model.RecentAppointments = upcoming.Take(3).ToList();

        foreach (AppointmentDto appointment in appointments.OrderByDescending(a => a.StartDateTimeUtc))
        {
            if (model.RecentAppointments.Count == 3)
            {
                break;
            }

            if (model.RecentAppointments.All(a => a.AppointmentId != appointment.AppointmentId))
            {
                model.RecentAppointments.Add(appointment);
            }
        }

        // The care team is made of doctors the patient has actually visited.
        model.CareTeam = appointments
            .Where(a => a.Status == AppointmentStatuses.Completed)
            .GroupBy(a => a.DoctorId)
            .Select(group => new CareTeamMemberViewModel
            {
                DoctorId = group.Key,
                DoctorName = group.OrderByDescending(a => a.StartDateTimeUtc).First().DoctorName,
                Specialization = group.OrderByDescending(a => a.StartDateTimeUtc).First().SpecializationName,
                LastVisitUtc = group.Max(a => a.StartDateTimeUtc)
            })
            .OrderByDescending(member => member.LastVisitUtc)
            .Take(4)
            .ToList();
    }

    private static void FillRecordsAndPrescriptions(
        PatientDashboardViewModel model,
        List<MedicalRecordApiDto> records)
    {
        model.RecordCount = records.Count;
        model.RecentRecords = records
            .OrderByDescending(record => record.CreatedAtUtc)
            .Take(3)
            .ToList();

        // Each record can have several prescription versions; the current one is shown.
        var currentPrescriptions = records
            .Select(record => new
            {
                Record = record,
                Prescription = record.Prescriptions.FirstOrDefault(p => p.IsCurrent)
                    ?? record.Prescriptions.OrderByDescending(p => p.VersionNumber).FirstOrDefault()
            })
            .Where(item => item.Prescription != null)
            .OrderByDescending(item => item.Prescription!.IssuedAtUtc)
            .ToList();

        model.PrescriptionCount = currentPrescriptions.Count;
        model.RecentPrescriptions = currentPrescriptions
            .Take(3)
            .Select(item => new PrescriptionSummaryViewModel
            {
                PrescriptionId = item.Prescription!.PrescriptionId,
                MedicalRecordId = item.Record.MedicalRecordId,
                DoctorName = item.Record.DoctorName,
                IssuedAtUtc = item.Prescription.IssuedAtUtc,
                MedicationCount = item.Prescription.Items.Count,
                MedicationNames = item.Prescription.Items.Count == 0
                    ? "No medicines listed"
                    : string.Join(", ", item.Prescription.Items.Select(i => i.MedicationName))
            })
            .ToList();
    }

    private static string FirstWord(string value)
    {
        string[] words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? "there" : words[0];
    }

    private static string GreetingFor(int cairoHour)
    {
        if (cairoHour >= 5 && cairoHour < 12)
        {
            return "Good morning";
        }

        if (cairoHour >= 12 && cairoHour < 17)
        {
            return "Good afternoon";
        }

        return "Good evening";
    }
}
