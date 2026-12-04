
using MediCare.Services.Dtos;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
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

        public async Task<IActionResult> Index()
        {
            var accessToken = HttpContext.Session.GetString("DoctorsAccessToken");

            if (string.IsNullOrWhiteSpace(accessToken))
                return RedirectToAction("Index", "DoctorsToken");

            try
            {
                var records =
                    await _medicalRecordsApiClient.GetMyRecordsAsync(accessToken);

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
            var accessToken = HttpContext.Session.GetString("DoctorsAccessToken");

            if (string.IsNullOrWhiteSpace(accessToken))
                return RedirectToAction("Index", "DoctorsToken");

            try
            {
                var record =
                    await _medicalRecordsApiClient.GetByAppointmentIdAsync(
                        appointmentId, accessToken);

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
            var accessToken = HttpContext.Session.GetString("DoctorsAccessToken");

            if (string.IsNullOrWhiteSpace(accessToken))
                return RedirectToAction("Index", "DoctorsToken");

            try
            {
                var appointment =
                    await _appointmentApiClient.GetAppointmentAsync(
                        appointmentId, accessToken);

                var status = appointment.Status.ToString();

                if (status != "Confirmed" && status != "Completed")
                {
                    TempData["Error"] =
                        "A medical record can only be created for confirmed or completed appointments.";

                    return RedirectToAction("Index", "Home");
                }

                ViewBag.Appointment = appointment;

                return View(new CreateMedicalRecordDto());
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Could not load appointment details.";
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int appointmentId,
            CreateMedicalRecordDto dto)
        {
            var accessToken = HttpContext.Session.GetString("DoctorsAccessToken");

            if (string.IsNullOrWhiteSpace(accessToken))
                return RedirectToAction("Index", "DoctorsToken");

            if (!ModelState.IsValid)
            {
                try
                {
                    ViewBag.Appointment =
                        await _appointmentApiClient.GetAppointmentAsync(
                            appointmentId, accessToken);
                }
                catch (HttpRequestException)
                {
                    return RedirectToAction("Index", "Home");
                }

                return View(dto);
            }

            try
            {
                await _medicalRecordsApiClient.CreateAsync(
                    appointmentId, dto, accessToken);

                TempData["Success"] = "Medical record created successfully.";

                return RedirectToAction(nameof(Details), new { appointmentId });
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Could not create the medical record. Please try again.");

                try
                {
                    ViewBag.Appointment =
                        await _appointmentApiClient.GetAppointmentAsync(
                            appointmentId, accessToken);
                }
                catch (HttpRequestException)
                {
                    return RedirectToAction("Index", "Home");
                }

                return View(dto);
            }
        }
    }
}
