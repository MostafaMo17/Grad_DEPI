using System.Threading.Tasks;
using MediCare.Web.Models;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace MediCare.Web.Controllers;

// The admin pages: doctors review, patients list, specializations.
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const string PendingDoctorCountCacheKey = "admin:pending-doctor-count";
    private readonly AdminApiClient _admin;
    private readonly IMemoryCache _cache;

    public AdminController(AdminApiClient admin, IMemoryCache cache)
    {
        _admin = admin;
        _cache = cache;
    }

    // GET /Admin/Doctors?status=Pending&search=&page=1
    [HttpGet]
    public async Task<IActionResult> Doctors(string? status, string? search, int page = 1)
    {
        var model = new AdminDoctorsViewModel
        {
            Status = string.IsNullOrWhiteSpace(status) ? "Pending" : status,
            Search = search,
            Page = page < 1 ? 1 : page
        };

        try
        {
            model.Result = await _admin.GetDoctorsAsync(model.Status, search, model.Page, 10);
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            // 401 and 403 are handled by ApiExceptionFilter.
            model.ErrorMessage = ex.Message;
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> ApproveDoctor(int id, string? status, string? search, int page = 1, string? returnUrl = null)
    {
        try
        {
            await _admin.ApproveDoctorAsync(id);
            _cache.Remove(PendingDoctorCountCacheKey);
            TempData["Success"] = "Doctor approved. The doctor was notified.";
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            TempData["Error"] = ex.Message;
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Doctors), new { status, search, page });
    }

    [HttpPost]
    public async Task<IActionResult> RejectDoctor(int id, string? reason, string? status, string? search, int page = 1)
    {
        try
        {
            await _admin.RejectDoctorAsync(id, reason ?? string.Empty);
            _cache.Remove(PendingDoctorCountCacheKey);
            TempData["Success"] = "Doctor rejected. The doctor was notified.";
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Doctors), new { status, search, page });
    }

    // GET /Admin/Patients?search=&page=1
    [HttpGet]
    public async Task<IActionResult> Patients(string? search, int page = 1)
    {
        var model = new AdminPatientsViewModel
        {
            Search = search,
            Page = page < 1 ? 1 : page
        };

        try
        {
            model.Result = await _admin.GetPatientsAsync(search, model.Page, 10);
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage = ex.Message;
        }

        return View(model);
    }

    // GET /Admin/Specializations
    [HttpGet]
    public async Task<IActionResult> Specializations()
    {
        var model = new AdminSpecializationsViewModel();

        try
        {
            model.Items = await _admin.GetSpecializationsAsync();
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            model.ErrorMessage = ex.Message;
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> CreateSpecialization(string? name)
    {
        try
        {
            await _admin.CreateSpecializationAsync(name ?? string.Empty);
            TempData["Success"] = "Specialization added.";
        }
        catch (ApiException ex) when (ex.StatusCode is not 401 and not 403)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Specializations));
    }
}