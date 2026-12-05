using System.Net;
using System.Text;
using MediCare.Services.Dtos;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    public class DoctorsController : Controller
    {
        private const string TokenKey = "DoctorsAccessToken";
        private static readonly int[] AllowedPageSizes = { 10, 20, 50 };

        private readonly DoctorsApiClient _doctorsApiClient;

        public DoctorsController(DoctorsApiClient doctorsApiClient)
        {
            _doctorsApiClient = doctorsApiClient;
        }

        // Display doctors list
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            string? specialty,
            string? sort,
            int page = 1,
            int pageSize = 10)
        {
            var accessToken = HttpContext.Session.GetString(TokenKey);

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return RedirectToAction("Index", "DoctorsToken");
            }

            try
            {
                var all = (await _doctorsApiClient.GetAllDoctorsAsync(accessToken)).ToList();

                // الأعداد والتخصصات من القائمة الكاملة (قبل الفلترة) علشان التابات تفضل صح
                ViewData["TotalCount"] = all.Count;
                ViewData["ApprovedCount"] = all.Count(d => d.ApprovalStatus == "Approved");
                ViewData["PendingCount"] = all.Count(d => d.ApprovalStatus == "Pending");
                ViewData["RejectedCount"] = all.Count(d => d.ApprovalStatus == "Rejected");
                ViewData["Specialties"] = all
                    .Select(d => d.Specialization)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s!)
                    .Distinct()
                    .OrderBy(s => s)
                    .ToList();

                var filtered = ApplySort(ApplyFilters(all, search, status, specialty), sort);

                // Pagination (في الـ Controller لأن الـ API بيرجّع القائمة كاملة)
                pageSize = AllowedPageSizes.Contains(pageSize) ? pageSize : AllowedPageSizes[0];
                var totalPages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)pageSize));
                page = Math.Clamp(page, 1, totalPages);

                var pageItems = filtered
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                ViewData["FilteredCount"] = filtered.Count;
                ViewData["Page"] = page;
                ViewData["PageSize"] = pageSize;
                ViewData["TotalPages"] = totalPages;

                ViewBag.Search = search;
                ViewBag.Status = status ?? "All";
                ViewBag.Specialty = specialty;
                ViewBag.Sort = sort ?? "default";

                return View(pageItems);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return SessionExpired();
            }
            catch (HttpRequestException ex)
            {
                ViewBag.Error = $"API request failed: {ex.Message}";
                return View(new List<DoctorDto>());
            }
        }

        // Export the (filtered) registry as CSV
        [HttpGet]
        public async Task<IActionResult> Export(
            string? search,
            string? status,
            string? specialty)
        {
            var accessToken = HttpContext.Session.GetString(TokenKey);

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return RedirectToAction("Index", "DoctorsToken");
            }

            try
            {
                var all = (await _doctorsApiClient.GetAllDoctorsAsync(accessToken)).ToList();
                var doctors = ApplyFilters(all, search, status, specialty);

                var sb = new StringBuilder();
                sb.AppendLine("Name,Specialization,LicenseNumber,Status");
                foreach (var d in doctors)
                {
                    sb.AppendLine(string.Join(',',
                        Csv(d.FullName), Csv(d.Specialization),
                        Csv(d.LicenseNumber), Csv(d.ApprovalStatus)));
                }

                var bytes = Encoding.UTF8.GetPreamble()
                    .Concat(Encoding.UTF8.GetBytes(sb.ToString()))
                    .ToArray();

                return File(bytes, "text/csv",
                    $"doctors-registry-{DateTime.UtcNow:yyyyMMdd}.csv");
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return SessionExpired();
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Could not export the registry. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Display Add New Doctor page
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var accessToken = HttpContext.Session.GetString(TokenKey);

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
            var accessToken = HttpContext.Session.GetString(TokenKey);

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
        private async Task<IActionResult> UpdateDoctorStatus(int id, bool approve)
        {
            var accessToken = HttpContext.Session.GetString(TokenKey);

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
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return SessionExpired();
            }
            catch (HttpRequestException)
            {
                TempData["Error"] =
                    "Could not update doctor status. Please check API authorization and try again.";
            }

            return RedirectBackToList();
        }

        // ---------------- helpers ----------------

        // Load specializations for the Create view
        private async Task LoadSpecializationsAsync()
        {
            ViewBag.Specializations =
                await _doctorsApiClient.GetSpecializationsAsync();
        }

        // التوكن منتهي أو مرفوض من الـ API: نمسحه ونرجّع لصفحة التوكن
        private IActionResult SessionExpired()
        {
            HttpContext.Session.Remove(TokenKey);
            TempData["Error"] = "Your session expired. Please get a new access token.";
            return RedirectToAction("Index", "DoctorsToken");
        }

        private static List<DoctorDto> ApplyFilters(
            IEnumerable<DoctorDto> doctors,
            string? search,
            string? status,
            string? specialty)
        {
            if (!string.IsNullOrWhiteSpace(search))
            {
                doctors = doctors.Where(d =>
                    (d.FullName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (d.Specialization?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (d.LicenseNumber?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                doctors = doctors.Where(d => d.ApprovalStatus == status);
            }

            if (!string.IsNullOrWhiteSpace(specialty))
            {
                doctors = doctors.Where(d => d.Specialization == specialty);
            }

            return doctors.ToList();
        }

        // default = نفس ترتيب الـ API
        private static List<DoctorDto> ApplySort(List<DoctorDto> doctors, string? sort) => sort switch
        {
            "name" => doctors.OrderBy(d => d.FullName, StringComparer.OrdinalIgnoreCase).ToList(),
            "specialty" => doctors.OrderBy(d => d.Specialization, StringComparer.OrdinalIgnoreCase)
                                  .ThenBy(d => d.FullName, StringComparer.OrdinalIgnoreCase).ToList(),
            "status" => doctors.OrderBy(d => d.ApprovalStatus == "Pending" ? 0 : d.ApprovalStatus == "Approved" ? 1 : 2)
                               .ThenBy(d => d.FullName, StringComparer.OrdinalIgnoreCase).ToList(),
            _ => doctors
        };

        // بعد Approve/Reject نرجع لنفس صفحة القائمة بنفس الفلاتر والصفحة (من الـ Referer)
        private IActionResult RedirectBackToList()
        {
            if (Uri.TryCreate(Request.Headers.Referer.ToString(), UriKind.Absolute, out var referer))
            {
                var path = referer.AbsolutePath.TrimEnd('/');
                var isList = path.Equals("/Doctors", StringComparison.OrdinalIgnoreCase)
                          || path.Equals("/Doctors/Index", StringComparison.OrdinalIgnoreCase);

                if (isList && Url.IsLocalUrl(referer.PathAndQuery))
                {
                    return LocalRedirect(referer.PathAndQuery);
                }
            }

            return RedirectToAction(nameof(Index));
        }

        // CSV escaping + حماية من formula injection في Excel
        private static string Csv(string? value)
        {
            var v = value ?? string.Empty;
            if (v.Length > 0 && "=+-@".Contains(v[0])) v = "'" + v;
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }
    }
}
