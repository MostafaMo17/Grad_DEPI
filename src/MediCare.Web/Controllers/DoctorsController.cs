
using MediCare.Services.Dtos;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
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

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            string? specialty)
        {
            var accessToken = await HttpContext.GetTokenAsync("access_token");

            if (string.IsNullOrEmpty(accessToken))
            {
                ViewBag.Error = "Admin access token is missing. Please login first.";
                return View(new List<DoctorDto>());
            }

            try
            {
                var doctors = await _doctorsApiClient.GetAllDoctorsAsync(accessToken);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    doctors = doctors.Where(d =>
                        (d.FullName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (d.Specialization?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (d.LicenseNumber?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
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
            catch (HttpRequestException)
            {
                ViewBag.Error = "Could not connect to the MediCare API.";
                return View(new List<DoctorDto>());
            }
        }
    }
}
