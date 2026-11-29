using System.Threading.Tasks;
using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers
{
    // Admin management: doctors, patients and specializations.
    // The cancel/list-appointment endpoints belong to another teammate; this controller does not touch them.
    [ApiController]
    [Route("api/v1/admin")]
    [Authorize(Roles = RoleNames.Admin)]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        // GET api/v1/admin/doctors?status=Pending&search=ali&page=1&pageSize=10
        [HttpGet("doctors")]
        public async Task<IActionResult> GetDoctors(
            [FromQuery] string? status,
            [FromQuery] string? search,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            return Ok(await _adminService.GetDoctorsAsync(status, search, page, pageSize));
        }

        // POST api/v1/admin/doctors/5/approve
        [HttpPost("doctors/{doctorId:int}/approve")]
        public async Task<IActionResult> ApproveDoctor(int doctorId)
        {
            return Ok(await _adminService.ApproveDoctorAsync(doctorId));
        }

        // POST api/v1/admin/doctors/5/reject
        [HttpPost("doctors/{doctorId:int}/reject")]
        public async Task<IActionResult> RejectDoctor(int doctorId, [FromBody] RejectDoctorDto dto)
        {
            return Ok(await _adminService.RejectDoctorAsync(doctorId, dto.Reason));
        }

        // GET api/v1/admin/patients?search=sara&page=1&pageSize=10
        [HttpGet("patients")]
        public async Task<IActionResult> GetPatients(
            [FromQuery] string? search,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            return Ok(await _adminService.GetPatientsAsync(search, page, pageSize));
        }

        // GET api/v1/admin/specializations
        [HttpGet("specializations")]
        public async Task<IActionResult> GetSpecializations()
        {
            return Ok(await _adminService.GetSpecializationsAsync());
        }

        // POST api/v1/admin/specializations
        [HttpPost("specializations")]
        public async Task<IActionResult> CreateSpecialization([FromBody] CreateSpecializationDto dto)
        {
            return Ok(await _adminService.CreateSpecializationAsync(dto.Name));
        }
    }
}