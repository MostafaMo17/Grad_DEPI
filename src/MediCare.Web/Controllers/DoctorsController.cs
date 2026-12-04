
using MediCare.Services.Dtos;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    public class DoctorsController : Controller
    {
        private readonly DoctorsApiClient _doctorsApiClient;

        public DoctorsController(DoctorsApiClient doctorsApiClient)
        {
            _doctorsApiClient = doctorsApiClient;
        }

        // Display doctors list
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            string? specialty)
        {
            var accessToken =
                HttpContext.Session.GetString("DoctorsAccessToken");

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return RedirectToAction("Index", "DoctorsToken");
            }

            try
            {
                var doctors =
                    await _doctorsApiClient.GetAllDoctorsAsync(accessToken);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    doctors = doctors.Where(d =>
                        (d.FullName?.Contains(
                            search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (d.Specialization?.Contains(
                            search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (d.LicenseNumber?.Contains(
                            search, StringComparison.OrdinalIgnoreCase) ?? false)
                    ).ToList();
                }

                if (!string.IsNullOrWhiteSpace(status) && status != "All")
                {
                    doctors = doctors
                        .Where(d => d.ApprovalStatus == status)
                        .ToList();
                }

                if (!string.IsNullOrWhiteSpace(specialty))
                {
                    doctors = doctors
                        .Where(d => d.Specialization == specialty)
                        .ToList();
                }

                ViewBag.Search = search;
                ViewBag.Status = status ?? "All";
                ViewBag.Specialty = specialty;

                return View(doctors);
            }
            catch (HttpRequestException ex)
            {
                ViewBag.Error = $"API request failed: {ex.Message}";
                return View(new List<DoctorDto>());
            }
        }

        // Display Add New Doctor page
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var accessToken =
                HttpContext.Session.GetString("DoctorsAccessToken");

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return RedirectToAction("Index", "DoctorsToken");
            }

            try
            {
                ViewBag.Specializations =
                    await _doctorsApiClient.GetSpecializationsAsync();

                return View(new RegisterDoctorDto());
            }
            catch (HttpRequestException)
            {
                TempData["Error"] =
                    "Could not load specializations. Please try again.";

                return RedirectToAction(nameof(Index));
            }
        }

        // Submit Add New Doctor form
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RegisterDoctorDto dto)
        {
            var accessToken =
                HttpContext.Session.GetString("DoctorsAccessToken");

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return RedirectToAction("Index", "DoctorsToken");
            }

            if (!ModelState.IsValid)
            {
                await LoadSpecializationsAsync();
                return View(dto);
            }

            try
            {
                await _doctorsApiClient.RegisterDoctorAsync(dto);

                TempData["Success"] =
                    "Doctor registered successfully and is waiting for Admin approval.";

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Could not register doctor. Please check the entered data and try again.");

                await LoadSpecializationsAsync();
                return View(dto);
            }
        }

        // Load specializations for the Create view
        private async Task LoadSpecializationsAsync()
        {
            ViewBag.Specializations =
                await _doctorsApiClient.GetSpecializationsAsync();
        }

        // Approve doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Approve(int id)
        {
            return UpdateDoctorStatus(id, true);
        }

        // Reject doctor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Reject(int id)
        {
            return UpdateDoctorStatus(id, false);
        }

        // Update doctor approval status
        private async Task<IActionResult> UpdateDoctorStatus(
            int id,
            bool approve)
        {
            var accessToken =
                HttpContext.Session.GetString("DoctorsAccessToken");

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return RedirectToAction("Index", "DoctorsToken");
            }

            try
            {
                if (approve)
                {
                    await _doctorsApiClient.ApproveDoctorAsync(id, accessToken);
                    TempData["Success"] = "Doctor approved successfully.";
                }
                else
                {
                    await _doctorsApiClient.RejectDoctorAsync(id, accessToken);
                    TempData["Success"] = "Doctor rejected successfully.";
                }
            }
            catch (HttpRequestException)
            {
                TempData["Error"] =
                    "Could not update doctor status. Please check API authorization and try again.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
