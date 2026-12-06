using System;
using System.Security.Claims;
using MediCare.Services.Dtos;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers
{
    [Route("api/v1/doctors")]
    [ApiController]
    public class DoctorsController : ControllerBase
    {
        private readonly IDoctorService _doctorService;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IAdminService _adminService;

        public DoctorsController(
            IDoctorService doctorService,
            IDoctorRepository doctorRepository,
            IAdminService adminService)
        {
            _doctorService = doctorService;
            _doctorRepository = doctorRepository;
            _adminService = adminService;
        }

        [HttpGet]
        public async Task<IActionResult> GetApprovedDoctors()
        {
            var doctors = await _doctorService.GetApprovedDoctorsAsync();
            return Ok(doctors);
        }

        // Legacy full-list endpoint used by the older MVC Doctors page.
        // Keep the paged/filterable endpoint in AdminController at /api/v1/admin/doctors.
        [HttpGet("~/api/v1/admin/doctors/all")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllDoctors()
        {
            var doctors = await _doctorService.GetAllDoctorsAsync();
            return Ok(doctors);
        }

        [HttpGet("{doctorId:int}")]
        public async Task<IActionResult> GetDoctorById(int doctorId)
        {
            var doctor = await _doctorService.GetDoctorByIdAsync(doctorId);

            if (doctor == null)
                return NotFound();

            return Ok(doctor);
        }

        [Authorize(Roles = "Doctor")]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateMyProfile(
            [FromBody] UpdateDoctorDto dto)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized();

            var doctor = await _doctorRepository.GetByUserIdAsync(userId);

            if (doctor == null)
                return NotFound(new { message = "Doctor profile not found." });

            await _doctorService.UpdateDoctorAsync(doctor.DoctorId, dto);

            return Ok(new
            {
                message = "Doctor profile updated successfully."
            });
        }

        [Obsolete("Use POST /api/v1/admin/doctors/{doctorId}/approve instead.")]
        [Authorize(Roles = "Admin")]
        [HttpPost("{doctorId:int}/approve")]
        public async Task<IActionResult> ApproveDoctor(int doctorId)
        {
            return Ok(await _adminService.ApproveDoctorAsync(doctorId));
        }

        [Obsolete("Use POST /api/v1/admin/doctors/{doctorId}/reject instead.")]
        [Authorize(Roles = "Admin")]
        [HttpPost("{doctorId:int}/reject")]
        public async Task<IActionResult> RejectDoctor(int doctorId, [FromBody] RejectDoctorDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Reason))
            {
                throw new BadRequestException("A rejection reason is required.");
            }

            return Ok(await _adminService.RejectDoctorAsync(doctorId, dto.Reason));
        }
    }
}
