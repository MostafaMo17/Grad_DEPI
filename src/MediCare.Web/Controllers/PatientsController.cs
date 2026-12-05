using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace MediCare.Web.Controllers;

[Authorize]
public class PatientsController : Controller
{
    private readonly PatientApiClient _patientApiClient;

    public PatientsController(PatientApiClient patientApiClient)
    {
        _patientApiClient = patientApiClient;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Patient)]
    public async Task<IActionResult> Profile()
    {
        try
        {
            PatientProfileApiDto profile = await _patientApiClient.GetMyProfileAsync();
            UpdatePatientProfileRequestDto model = new()
            {
                DateOfBirth = profile.DateOfBirth,
                Gender = profile.Gender,
                MedicalHistory = profile.MedicalHistory,
                Allergies = profile.Allergies
            };

            ViewBag.FullName = profile.FullName;
            ViewBag.Email = profile.Email;
            ViewBag.PhoneNumber = profile.PhoneNumber;
            return View(model);
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "Home");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Patient)]
    public async Task<IActionResult> Profile(UpdatePatientProfileRequestDto model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _patientApiClient.UpdateMyProfileAsync(model);
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Profile));
        }
        catch (ApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            PatientProfileApiDto profile = await _patientApiClient.GetByIdAsync(id);
            return View(profile);
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "Home");
        }
    }
}