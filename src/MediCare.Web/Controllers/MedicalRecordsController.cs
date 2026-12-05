
using MediCare.Services.Dtos;
using MediCare.Web.Models;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = AppRoles.Doctor)]
    public class MedicalRecordsController : Controller
    {
        private readonly MedicalRecordsApiClient _medicalRecordsApiClient;
        private readonly AppointmentApiClient _appointmentApiClient;

        public MedicalRecordsController(
            MedicalRecordsApiClient medicalRecordsApiClient,
            AppointmentApiClient appointmentApiClient)
        {
            _medicalRecordsApiClient = medicalRecordsApiClient;
            _appointmentApiClient = appointmentApiClient;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                var records = await _medicalRecordsApiClient.GetMyRecordsAsync();

                return View(records);
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Could not load medical records.";
                return View(new List<MedicalRecordDto>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int appointmentId)
        {
            try
            {
                var record =
                    await _medicalRecordsApiClient.GetByAppointmentIdAsync(
                        appointmentId);

                if (record == null)
                    return NotFound();

                return View(record);
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Could not load this medical record.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create(int appointmentId)
        {
            try
            {
                var appointment =
                    await _appointmentApiClient.GetAppointmentAsync(appointmentId);

                if (appointment.Status != "Confirmed" &&
                    appointment.Status != "Completed")
                {
                    TempData["Error"] =
                        "A medical record can only be created for confirmed or completed appointments.";

                    return RedirectToAction(
                        "Details",
                        "DoctorAppointments",
                        new { id = appointmentId });
                }

                ViewBag.Appointment = appointment;

                return View(new CreateMedicalRecordDto());
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Could not load appointment details.";

                return RedirectToAction(
                    "Details",
                    "DoctorAppointments",
                    new { id = appointmentId });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int appointmentId,
            CreateMedicalRecordDto dto)
        {
            if (!ModelState.IsValid)
            {
                try
                {
                    ViewBag.Appointment =
                        await _appointmentApiClient.GetAppointmentAsync(appointmentId);
                }
                catch (HttpRequestException)
                {
                    return RedirectToAction(
                        "Details",
                        "DoctorAppointments",
                        new { id = appointmentId });
                }

                return View(dto);
            }

            try
            {
                await _medicalRecordsApiClient.CreateAsync(appointmentId, dto);

                TempData["AppointmentSuccess"] =
                    "Medical record created successfully.";

                return RedirectToAction(
                    "Details",
                    "DoctorAppointments",
                    new { id = appointmentId });
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Could not create the medical record. Please try again.");

                try
                {
                    ViewBag.Appointment =
                        await _appointmentApiClient.GetAppointmentAsync(appointmentId);
                }
                catch (HttpRequestException)
                {
                    return RedirectToAction(
                        "Details",
                        "DoctorAppointments",
                        new { id = appointmentId });
                }

                return View(dto);
            }
        }
    }
}
