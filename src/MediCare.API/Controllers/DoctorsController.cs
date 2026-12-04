using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MediCare.API.Controllers
{
    [Route("api/v1/doctors")]
    [ApiController]
    public class DoctorsController : ControllerBase
    {
        private readonly IDoctorService _doctorService;
        private readonly IDoctorRepository _doctorRepository;

        public DoctorsController(
            IDoctorService doctorService,
            IDoctorRepository doctorRepository)
        {
            _doctorService = doctorService;
            _doctorRepository = doctorRepository;
        }

        [HttpGet]
        public async Task<IActionResult> GetApprovedDoctors()
        {
            var doctors = await _doctorService.GetApprovedDoctorsAsync();
            return Ok(doctors);
        }

        [HttpGet("~/api/v1/admin/doctors")]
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

        [Authorize(Roles = "Admin")]
        [HttpPost("{doctorId:int}/approve")]
        public async Task<IActionResult> ApproveDoctor(int doctorId)
        {
            await _doctorService.ApproveDoctorAsync(doctorId);

            return Ok(new
            {
                message = "Doctor approved successfully."
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{doctorId:int}/reject")]
        public async Task<IActionResult> RejectDoctor(int doctorId)
        {
            await _doctorService.RejectDoctorAsync(doctorId);

            return Ok(new
            {
                message = "Doctor rejected successfully."
            });
        }
    }
}