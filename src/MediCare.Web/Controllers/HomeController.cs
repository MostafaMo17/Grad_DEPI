using System.Diagnostics;
using System.Security.Claims;
using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class HomeController : Controller
{
    private readonly ReportsApiClient _reports;
    private readonly AdminApiClient _admin;
    private readonly AppointmentApiClient _appointments;

    public HomeController(ReportsApiClient reports, AdminApiClient admin, AppointmentApiClient appointments)
    {
        _reports = reports;
        _admin = admin;
        _appointments = appointments;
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

    // The dashboard. Admins get the full console, patients and doctors keep their simple page.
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

        if (role != AppRoles.Admin)
        {
            return View(new DashboardViewModel());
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

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
