using MediCare.API.Extensions;
using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers
{
    [ApiController]
    [Route("api/v1/appointments")]
    public class AppointmentsController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentsController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        // POST api/v1/appointments
        // The patient id comes from the token, never from the body
        // 400 invalid time or slot, 404 doctor, 409 slot already taken
        [HttpPost]
        [Authorize(Roles = RoleNames.Patient)]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create([FromBody] CreateAppointmentDto dto)
        {
            AppointmentDto appointment = await _appointmentService.CreateAsync(User.GetUserId(), dto);
            return StatusCode(StatusCodes.Status201Created, appointment);
        }
    }
}