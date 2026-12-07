using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class HomeController : Controller
{
    // الأسبوع عندنا بيبدأ السبت
    private static readonly string[] WeekLabels = { "SAT", "SUN", "MON", "TUE", "WED", "THU", "FRI" };

    private readonly ReportsApiClient _reports;
    private readonly AdminApiClient _admin;
    private readonly AppointmentApiClient _appointments;
    private readonly MedicalRecordApiClient _records;
    private readonly MediCareApiClient _api;

    public HomeController(
        ReportsApiClient reports,
        AdminApiClient admin,
        AppointmentApiClient appointments,
        MedicalRecordApiClient records,
        MediCareApiClient api)
    {
        _reports = reports;
        _admin = admin;
        _appointments = appointments;
        _records = records;
        _api = api;
    }

    // The public home page. A logged-in user goes straight to the dashboard.
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Dashboard");
        }

        return View();
    }

    public IActionResult Roles()
    {
        return View();
    }

    // The dashboard. Each role gets its own view, in the same console shell.
    [Authorize]
    public async Task<IActionResult> Dashboard(int days = 30)
    {
        string role = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
        string status = User.FindFirst(AppClaims.DoctorApprovalStatus)?.Value ?? string.Empty;

        // Patients have their own home page.
        if (role == AppRoles.Patient)
        {
            return RedirectToAction("Index", "PatientDashboard");
        }

        // A doctor that is not approved yet can only see the "pending approval" page.
        if (role == AppRoles.Doctor && status != DoctorApprovalStatuses.Approved)
        {
            return RedirectToAction("PendingApproval", "Account");
        }

        if (role == AppRoles.Doctor)
        {
            return View("DoctorDashboard", await BuildDoctorAsync());
        }

        if (role == AppRoles.Patient)
        {
            return View("PatientDashboard", await BuildPatientAsync());
        }

        if (days != 7 && days != 30 && days != 90)
        {
            days = 30;
        }

        DashboardViewModel model = new DashboardViewModel { Days = days };

        // The numbers and the charts.
        try
        {
            model.Summary = await _reports.GetSummaryAsync();
            model.ByStatus = await _reports.GetByStatusAsync();
            model.Daily = await _reports.GetDailyAsync(days);
            model.DoctorsPerSpecialization = await _reports.GetDoctorsPerSpecializationAsync();
            model.TopDoctors = await _reports.GetTopDoctorsAsync(5);
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            // 401 and 403 are handled by ApiExceptionFilter.
            model.ErrorMessage = ex.Message;
        }

        // The two lists are separate: if one of them fails, the numbers above still show.
        try
        {
            PagedResultDto<DoctorListItemDto> pending = await _admin.GetDoctorsAsync("Pending", null, 1, 4);
            model.PendingDoctors = pending.Items;
            model.PendingDoctorCount = pending.TotalCount;
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage ??= ex.Message;
        }

        try
        {
            DateOnly today = CairoTime.Today();
            PagedResultDto<AppointmentDto> todayList =
                await _appointments.GetAdminAppointmentsAsync(null, today, today, true, 1, 6);
            model.TodayAppointments = todayList.Items;
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage ??= ex.Message;
        }

        return View(model);
    }

    // ---------------------------------------------------------------- doctor

    private async Task<DoctorDashboardViewModel> BuildDoctorAsync()
    {
        DoctorDashboardViewModel model = new DoctorDashboardViewModel();

        DateOnly today = CairoTime.Today();
        DateOnly weekStart = StartOfWeek(today);
        DateOnly weekEnd = weekStart.AddDays(6);

        // طلب واحد بيجيب الأسبوع الحالي والشهر الجاي، ومنه بنحسب النهاردة والطلبات والرسمة.
        try
        {
            PagedResultDto<AppointmentDto> mine = await _appointments.GetMyAppointmentsAsync(
                null, weekStart, today.AddDays(30), true, 1, 200);

            List<AppointmentDto> items = mine.Items ?? new List<AppointmentDto>();

            model.TodayAppointments = items
                .Where(a => CairoTime.DateOf(a.StartDateTimeUtc) == today)
                .OrderBy(a => a.StartDateTimeUtc)
                .ToList();
            model.TodayCount = model.TodayAppointments.Count;

            model.PendingRequests = items
                .Where(a => a.Status == AppointmentStatuses.Pending)
                .OrderBy(a => a.StartDateTimeUtc)
                .ToList();
            model.PendingCount = model.PendingRequests.Count;

            List<AppointmentDto> weekItems = items
                .Where(a =>
                {
                    DateOnly day = CairoTime.DateOf(a.StartDateTimeUtc);
                    return day >= weekStart && day <= weekEnd;
                })
                .ToList();

            model.WeekTotal = weekItems.Count;
            model.WeekPatientCount = weekItems.Select(a => a.PatientId).Distinct().Count();

            int busiest = weekItems
                .GroupBy(a => CairoTime.DateOf(a.StartDateTimeUtc))
                .Select(g => g.Count())
                .DefaultIfEmpty(0)
                .Max();

            for (int i = 0; i < 7; i++)
            {
                DateOnly day = weekStart.AddDays(i);
                int count = weekItems.Count(a => CairoTime.DateOf(a.StartDateTimeUtc) == day);

                model.Week.Add(new DoctorWeekDay
                {
                    Label = WeekLabels[i],
                    Count = count,
                    Percent = busiest == 0 ? 4 : Math.Max(4, (int)Math.Round(count * 100.0 / busiest)),
                    IsToday = day == today
                });
            }

            DoctorWeekDay? top = model.Week.OrderByDescending(d => d.Count).FirstOrDefault();
            model.BusiestDay = top != null && top.Count > 0 ? top.Label : string.Empty;
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage = ex.Message;
        }

        // المواعيد المكتملة من أول الشهر.
        try
        {
            DateOnly first = new DateOnly(today.Year, today.Month, 1);
            PagedResultDto<AppointmentDto> done = await _appointments.GetMyAppointmentsAsync(
                AppointmentStatuses.Completed, first, today, true, 1, 1);
            model.MonthCompletedCount = done.TotalCount;
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage ??= ex.Message;
        }

        // آخر السجلات اللي كتبها.
        try
        {
            List<MedicalRecordApiDto> records = await _records.GetMineAsync();
            model.RecentRecords = records
                .OrderByDescending(r => r.CreatedAtUtc)
                .Take(3)
                .ToList();
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage ??= ex.Message;
        }

        // مواعيد العيادة: أقرب بداية وأبعد نهاية من الأيام اللي شغال فيها.
        try
        {
            List<ApiDoctorSchedule> schedules = await _api.GetMySchedulesAsync();
            List<ApiDoctorSchedule> working = schedules.Where(s => s.IsAvailable).ToList();

            if (working.Count > 0)
            {
                TimeOnly start = working.Min(s => s.StartTime);
                TimeOnly end = working.Max(s => s.EndTime);
                model.ClinicHours = working.Count + " days · " + start.ToString("HH:mm", CultureInfo.InvariantCulture) + " – " + end.ToString("HH:mm", CultureInfo.InvariantCulture);
            }
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage ??= ex.Message;
        }

        // أقرب إجازة جاية.
        try
        {
            List<DoctorVacationDto> vacations = await _appointments.GetVacationsAsync();
            DoctorVacationDto? next = vacations
                .Where(v => v.EndDate >= today)
                .OrderBy(v => v.StartDate)
                .FirstOrDefault();

            if (next != null)
            {
                model.NextTimeOff = next.StartDate == next.EndDate
                    ? next.StartDate.ToString("d MMM", CultureInfo.InvariantCulture)
                    : next.StartDate.ToString("d MMM", CultureInfo.InvariantCulture) + " – " + next.EndDate.ToString("d MMM", CultureInfo.InvariantCulture);
            }
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage ??= ex.Message;
        }

        return model;
    }

    // ---------------------------------------------------------------- patient

    private async Task<PatientDashboardViewModel> BuildPatientAsync()
    {
        PatientDashboardViewModel model = new PatientDashboardViewModel();
        DateTime nowUtc = DateTime.UtcNow;

        try
        {
            PagedResultDto<AppointmentDto> mine = await _appointments.GetMyAppointmentsAsync(
                null, null, null, false, 1, 100);

            List<AppointmentDto> items = mine.Items ?? new List<AppointmentDto>();

            List<AppointmentDto> upcoming = items
                .Where(a => (a.Status == AppointmentStatuses.Pending || a.Status == AppointmentStatuses.Confirmed)
                            && a.StartDateTimeUtc >= nowUtc)
                .OrderBy(a => a.StartDateTimeUtc)
                .ToList();

            model.UpcomingCount = upcoming.Count;
            model.NextAppointment = upcoming.FirstOrDefault();
            model.Upcoming = upcoming.Take(4).ToList();

            model.Recent = items
                .Where(a => a.StartDateTimeUtc < nowUtc)
                .OrderByDescending(a => a.StartDateTimeUtc)
                .Take(3)
                .ToList();

            // دكاترة تعالج عندهم: آخر زيارة لكل دكتور.
            model.CareTeam = items
                .Where(a => a.Status == AppointmentStatuses.Completed)
                .GroupBy(a => a.DoctorId)
                .Select(g =>
                {
                    AppointmentDto last = g.OrderByDescending(a => a.StartDateTimeUtc).First();
                    return new PatientCareMember
                    {
                        DoctorId = g.Key,
                        Name = last.DoctorName,
                        Specialization = last.SpecializationName,
                        LastVisitUtc = g.Max(a => a.StartDateTimeUtc)
                    };
                })
                .OrderByDescending(m => m.LastVisitUtc)
                .Take(3)
                .ToList();
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage = ex.Message;
        }

        try
        {
            PagedResultDto<AppointmentDto> done = await _appointments.GetMyAppointmentsAsync(
                AppointmentStatuses.Completed, null, null, false, 1, 1);
            model.CompletedCount = done.TotalCount;
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage ??= ex.Message;
        }

        try
        {
            List<MedicalRecordApiDto> records = await _records.GetMineAsync();

            model.RecordCount = records.Count;
            model.RecentRecords = records
                .OrderByDescending(r => r.CreatedAtUtc)
                .Take(3)
                .ToList();

            List<PatientPrescriptionRow> rows = new List<PatientPrescriptionRow>();

            foreach (MedicalRecordApiDto record in records.OrderByDescending(r => r.CreatedAtUtc))
            {
                if (record.Prescriptions == null || record.Prescriptions.Count == 0)
                {
                    continue;
                }

                PrescriptionApiDto current =
                    record.Prescriptions.FirstOrDefault(p => p.IsCurrent) ?? record.Prescriptions[0];

                rows.Add(new PatientPrescriptionRow
                {
                    MedicalRecordId = record.MedicalRecordId,
                    Title = current.Items.Count > 0 ? current.Items[0].MedicationName : "Prescription",
                    DoctorName = record.DoctorName,
                    IssuedAtUtc = current.IssuedAtUtc,
                    ItemCount = current.Items.Count
                });
            }

            model.PrescriptionCount = rows.Count;
            model.RecentPrescriptions = rows.Take(3).ToList();
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage ??= ex.Message;
        }

        return model;
    }

    // الأسبوع بيبدأ السبت
    private static DateOnly StartOfWeek(DateOnly date)
    {
        int diff = ((int)date.DayOfWeek - (int)DayOfWeek.Saturday + 7) % 7;
        return date.AddDays(-diff);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}