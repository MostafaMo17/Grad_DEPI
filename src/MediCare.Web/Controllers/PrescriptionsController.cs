using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Web.Controllers;

[Authorize(Policy = "ClinicalAccess")]
public class PrescriptionsController : Controller
{
    private readonly PrescriptionApiClient _prescriptionApiClient;

    public PrescriptionsController(PrescriptionApiClient prescriptionApiClient)
    {
        _prescriptionApiClient = prescriptionApiClient;
    }

    [HttpGet]
    public async Task<IActionResult> ByMedicalRecord(int medicalRecordId)
    {
        try
        {
            List<PrescriptionApiDto> prescriptions = await _prescriptionApiClient.GetByMedicalRecordIdAsync(medicalRecordId);
            PrescriptionApiDto? current = await _prescriptionApiClient.GetCurrentByMedicalRecordIdAsync(medicalRecordId);

            ViewBag.MedicalRecordId = medicalRecordId;
            ViewBag.CurrentPrescription = current;
            return View(prescriptions);
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "MedicalRecords");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            PrescriptionApiDto prescription = await _prescriptionApiClient.GetByIdAsync(id);
            return View(prescription);
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "MedicalRecords");
        }
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Doctor)]
    public IActionResult Create(int medicalRecordId)
    {
        CreatePrescriptionRequestDto model = new()
        {
            MedicalRecordId = medicalRecordId,
            Items = new List<CreatePrescriptionItemRequestDto>
            {
                new()
            }
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Create(CreatePrescriptionRequestDto model)
    {
        if (model.Items == null || model.Items.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "At least one medication item is required.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            PrescriptionApiDto created = await _prescriptionApiClient.CreateVersionAsync(model);
            TempData["Success"] = $"Prescription version {created.VersionNumber} created successfully.";
            return RedirectToAction(nameof(Details), new { id = created.PrescriptionId });
        }
        catch (ApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }
}