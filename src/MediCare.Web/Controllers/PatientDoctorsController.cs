using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = AppRoles.Patient)]
public sealed class PatientDoctorsController : Controller
{
    private readonly IMediCareApiClient _apiClient;

    public PatientDoctorsController(IMediCareApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        PatientDoctorsListViewModel model = new() { Search = search };

        try
        {
            List<DoctorApiDto> doctors = await _apiClient.GetApprovedDoctorsAsync();
            if (!string.IsNullOrWhiteSpace(search))
            {
                doctors = doctors.Where(doctor =>
                    doctor.FullName.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || doctor.Specialization.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            model.Doctors = doctors;
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            model.LoadError = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            model.LoadError = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            DoctorApiDto doctor = await _apiClient.GetApprovedDoctorAsync(id);
            return View(new PatientDoctorDetailsViewModel { Doctor = doctor });
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            if (ex.StatusCode == 404)
            {
                return NotFound();
            }

            return View("Details", new PatientDoctorDetailsViewModel
            {
                LoadError = AppointmentDisplay.ErrorText(ex)
            });
        }
        catch (HttpRequestException)
        {
            return View("Details", new PatientDoctorDetailsViewModel
            {
                LoadError = "Cannot reach the API. Make sure MediCare.API is running."
            });
        }
    }
}
