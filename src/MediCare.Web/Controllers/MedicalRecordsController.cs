using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace MediCare.Web.Controllers;

// Medical records are read by the owning patient, an authorized doctor, or an Admin.
// Creating and editing is limited to doctors; the API repeats every check.
// The ClinicalAccess policy lets patients/admins in, but only approved doctors.
[Authorize(Policy = "ClinicalAccess")]
public class MedicalRecordsController : Controller
{
    private readonly MedicalRecordApiClient _medicalRecordApiClient;
    private readonly AppointmentApiClient _appointmentApiClient;
    private readonly ILogger<MedicalRecordsController> _logger;

    public MedicalRecordsController(
        MedicalRecordApiClient medicalRecordApiClient,
        AppointmentApiClient appointmentApiClient,
        ILogger<MedicalRecordsController> logger)
    {
        _medicalRecordApiClient = medicalRecordApiClient;
        _appointmentApiClient = appointmentApiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            List<MedicalRecordApiDto> records = await _medicalRecordApiClient.GetMineAsync();
            return View(records);
        }
        catch (ApiException ex)
        {
            SetReadError(ex);
            return View(new List<MedicalRecordApiDto>());
        }
        catch (HttpRequestException ex)
        {
            SetReadError(ex);
            return View(new List<MedicalRecordApiDto>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            MedicalRecordApiDto record = await _medicalRecordApiClient.GetByIdAsync(id);
            return View(record);
        }
        catch (ApiException ex)
        {
            SetReadError(ex);
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException ex)
        {
            SetReadError(ex);
            return RedirectToAction(nameof(Index));
        }
    }

    // List the records of one patient (allowed by the API for that patient,
    // an Admin, or a doctor who has a relationship with the patient).
    [HttpGet]
    public async Task<IActionResult> ByPatient(int patientId)
    {
        try
        {
            List<MedicalRecordApiDto> records = await _medicalRecordApiClient
                .GetByPatientIdAsync(patientId);

            ViewBag.PatientId = patientId;
            return View(nameof(Index), records);
        }
        catch (ApiException ex)
        {
            SetReadError(ex);
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException ex)
        {
            SetReadError(ex);
            return RedirectToAction(nameof(Index));
        }
    }

    // Resolve the record for an appointment. If none exists yet, a doctor is
    // taken to the create form when the appointment can have a record.
    [HttpGet]
    public async Task<IActionResult> ByAppointment(int appointmentId)
    {
        try
        {
            AppointmentDto appointment = await _appointmentApiClient
                .GetAppointmentAsync(appointmentId);

            MedicalRecordApiDto? existing = await _medicalRecordApiClient
                .GetByAppointmentIdAsync(appointmentId);

            if (existing != null)
            {
                return RedirectToAction(nameof(Details), new { id = existing.MedicalRecordId });
            }

            if (User.IsInRole(AppRoles.Doctor)
                && (appointment.Status == AppointmentStatuses.Confirmed
                    || appointment.Status == AppointmentStatuses.Completed))
            {
                return RedirectToAction(nameof(Create), new { appointmentId });
            }

            TempData["AppointmentError"] = "No medical record exists for this appointment yet.";

            if (User.IsInRole(AppRoles.Patient))
            {
                return RedirectToAction("Details", "PatientAppointments", new { id = appointmentId });
            }

            if (User.IsInRole(AppRoles.Doctor))
            {
                return RedirectToAction("Details", "DoctorAppointments", new { id = appointmentId });
            }

            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            SetReadError(ex);
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException ex)
        {
            SetReadError(ex);
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Create(int appointmentId)
    {
        try
        {
            AppointmentDto appointment = await _appointmentApiClient
                .GetAppointmentAsync(appointmentId);

            if (appointment.Status != AppointmentStatuses.Confirmed
                && appointment.Status != AppointmentStatuses.Completed)
            {
                TempData["AppointmentError"] =
                    "Medical records can only be created for confirmed or completed appointments.";
                return RedirectToAction("Details", "DoctorAppointments", new { id = appointmentId });
            }

            MedicalRecordApiDto? existing = await _medicalRecordApiClient
                .GetByAppointmentIdAsync(appointmentId);

            if (existing != null)
            {
                return RedirectToAction(nameof(Details), new { id = existing.MedicalRecordId });
            }

            ViewBag.Appointment = appointment;
            return View(new CreateMedicalRecordRequestDto { AppointmentId = appointmentId });
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Create(CreateMedicalRecordRequestDto model)
    {
        if (!ModelState.IsValid)
        {
            await TryLoadAppointmentAsync(model.AppointmentId);
            return View(model);
        }

        try
        {
            MedicalRecordApiDto created = await _medicalRecordApiClient
                .CreateForAppointmentAsync(model.AppointmentId, model);

            TempData["Success"] = "Medical record created successfully.";
            return RedirectToAction(nameof(Details), new { id = created.MedicalRecordId });
        }
        catch (ApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await TryLoadAppointmentAsync(model.AppointmentId);
            return View(model);
        }
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            MedicalRecordApiDto record = await _medicalRecordApiClient.GetByIdAsync(id);

            UpdateMedicalRecordRequestDto model = new()
            {
                Symptoms = record.Symptoms,
                Diagnosis = record.Diagnosis,
                TreatmentNotes = record.TreatmentNotes
            };

            ViewBag.Record = record;
            return View(model);
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Doctor)]
    public async Task<IActionResult> Edit(int id, UpdateMedicalRecordRequestDto model)
    {
        if (!ModelState.IsValid)
        {
            await TryLoadRecordAsync(id);
            return View(model);
        }

        try
        {
            await _medicalRecordApiClient.UpdateAsync(id, model);
            TempData["Success"] = "Medical record updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await TryLoadRecordAsync(id);
            return View(model);
        }
    }

    private void SetReadError(Exception ex)
    {
        _logger.LogError(ex, "Medical record API read failed.");

        TempData["Error"] = ex is HttpRequestException
            ? "Cannot reach the API. Make sure MediCare.API is running and Api:BaseUrl points to it."
            : ex.Message;
    }

    private async Task TryLoadAppointmentAsync(int appointmentId)
    {
        if (appointmentId <= 0)
        {
            return;
        }

        try
        {
            ViewBag.Appointment = await _appointmentApiClient
                .GetAppointmentAsync(appointmentId);
        }
        catch (ApiException)
        {
        }
    }

    private async Task TryLoadRecordAsync(int medicalRecordId)
    {
        try
        {
            ViewBag.Record = await _medicalRecordApiClient
                .GetByIdAsync(medicalRecordId);
        }
        catch (ApiException)
        {
        }
    }
}
