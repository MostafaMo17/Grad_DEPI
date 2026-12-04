using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers
{
    [ApiController]
    [Route("api/v1/doctors/{doctorId:int}/availability")]
    [AllowAnonymous]
    public class DoctorAvailabilityController : ControllerBase
    {
        private readonly IAvailabilityService _availabilityService;

        public DoctorAvailabilityController(IAvailabilityService availabilityService)
        {
            _availabilityService = availabilityService;
        }

        // GET api/v1/doctors/7/availability?from=2026-12-06&to=2026-12-12
        // Public: patients can look at free slots before logging in.
        // 400 invalid range (max 31 days), 404 doctor not found / not approved
        [HttpGet]
        [ProducesResponseType(typeof(AvailabilityDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get(int doctorId, [FromQuery] DateOnly from, [FromQuery] DateOnly to)
        {
            AvailabilityDto availability = await _availabilityService.GetAvailabilityAsync(doctorId, from, to);
            return Ok(availability);
        }
    }
}