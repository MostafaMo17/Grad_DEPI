using System.Threading.Tasks;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers
{
    [ApiController]
    [Route("api/v1/admin/reports")]
    [Authorize(Roles = RoleNames.Admin)]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _reportService;

        public ReportsController(IReportService reportService)
        {
            _reportService = reportService;
        }

        // GET api/v1/admin/reports/summary
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary()
        {
            return Ok(await _reportService.GetSummaryAsync());
        }

        // GET api/v1/admin/reports/appointments
        [HttpGet("appointments-by-status")]
        public async Task<IActionResult> GetAppointmentsByStatus()
        {
            return Ok(await _reportService.GetAppointmentsByStatusAsync());
        }

        // GET api/v1/admin/reports/daily
        [HttpGet("appointments-daily")]
        public async Task<IActionResult> GetAppointmentsDaily([FromQuery] int days = 30)
        {
            return Ok(await _reportService.GetDailyAppointmentsAsync(days));
        }

        // GET api/v1/admin/reports/doctors-per-specialization
        [HttpGet("doctors-per-specialization")]
        public async Task<IActionResult> GetDoctorsPerSpecialization()
        {
            return Ok(await _reportService.GetDoctorsPerSpecializationAsync());
        }

        // GET api/v1/admin/reports/top-doctors?count=5
        [HttpGet("top-doctors")]
        public async Task<IActionResult> GetTopDoctors([FromQuery] int count = 5)
        {
            return Ok(await _reportService.GetTopDoctorsAsync(count));
        }
    }
}