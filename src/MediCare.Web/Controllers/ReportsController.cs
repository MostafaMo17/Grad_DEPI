using MediCare.Web.Models;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// Admin reports and statistics page with charts.
[Authorize(Roles = "Admin")]
public class ReportsController : Controller
{
    private readonly ReportsApiClient _reports;

    public ReportsController(ReportsApiClient reports)
    {
        _reports = reports;
    }

    // GET /Reports?days=30
    [HttpGet]
    public async Task<IActionResult> Index(int days = 30)
    {
        if (days != 7 && days != 30 && days != 90) days = 30;

        var model = new ReportsViewModel { Days = days };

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

        return View(model);
    }
}