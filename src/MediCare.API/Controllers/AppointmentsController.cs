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

        // GET api/v1/appointments/me?status=Pending&from=2026-12-01&to=2026-12-31&ascending=true&page=1&pageSize=20
        // A patient gets their own appointments, approved doctor gets the assigned to them
        [HttpGet("me")]
        [Authorize(Roles = RoleNames.Patient + "," + RoleNames.Doctor)]
        [ProducesResponseType(typeof(PagedResultDto<AppointmentDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMine([FromQuery] AppointmentQueryDto query)
        {
            int userId = User.GetUserId();
            PagedResultDto<AppointmentDto> result;

            if (User.GetRole() == RoleNames.Doctor)
            {
                result = await _appointmentService.GetDoctorAppointmentsAsync(userId, query);
            }
            else
            {
                result = await _appointmentService.GetPatientAppointmentsAsync(userId, query);
            }

            return Ok(result);
        }

        // GET api/v1/appointments/5
        [HttpGet("{appointmentId:int}")]
        [Authorize]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetById(int appointmentId)
        {
            AppointmentDto appointment = await _appointmentService.GetByIdAsync(User.GetUserId(), User.GetRole(), appointmentId);
            return Ok(appointment);
        }
    }
}