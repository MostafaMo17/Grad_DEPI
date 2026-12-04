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

        // POST api/v1/appointments/5/confirm
        // 404 not your appointment, 409 already processed / expired / inside a vacation
        [HttpPost("{appointmentId:int}/confirm")]
        [Authorize(Policy = "ApprovedDoctor")]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Confirm(int appointmentId)
        {
            AppointmentDto appointment = await _appointmentService.ConfirmAsync(User.GetUserId(), appointmentId);
            return Ok(appointment);
        }

        // POST api/v1/appointments/5/reject  
        [HttpPost("{appointmentId:int}/reject")]
        [Authorize(Policy = "ApprovedDoctor")]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Reject(int appointmentId, [FromBody] RejectAppointmentDto dto)
        {
            AppointmentDto appointment = await _appointmentService.RejectAsync(User.GetUserId(), appointmentId, dto);
            return Ok(appointment);
        }

        // POST api/v1/appointments/5/complete  (Confirmed appointments, after the start time)
        [HttpPost("{appointmentId:int}/complete")]
        [Authorize(Policy = "ApprovedDoctor")]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Complete(int appointmentId)
        {
            AppointmentDto appointment = await _appointmentService.CompleteAsync(User.GetUserId(), appointmentId);
            return Ok(appointment);
        }

        // POST api/v1/appointments/5/no-show  (Confirmed appointments, after the start time)
        [HttpPost("{appointmentId:int}/no-show")]
        [Authorize(Policy = "ApprovedDoctor")]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> NoShow(int appointmentId)
        {
            AppointmentDto appointment = await _appointmentService.NoShowAsync(User.GetUserId(), appointmentId);
            return Ok(appointment);
        }

        // POST api/v1/appointments/5/cancel
        // Patient: own appointment and more than 24 hours before the start Admin: any time.
        // 409 not Pending/Confirmed, or less than 24 hours left
        [HttpPost("{appointmentId:int}/cancel")]
        [Authorize(Roles = RoleNames.Patient + "," + RoleNames.Admin)]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Cancel(int appointmentId)
        {
            AppointmentDto appointment = await _appointmentService.CancelAsync(User.GetUserId(), User.GetRole(), appointmentId);
            return Ok(appointment);
        }

        // POST api/v1/appointments/5/reschedule  
        // 400 invalid time or slot, 409 less than 24 hours left / slot taken
        [HttpPost("{appointmentId:int}/reschedule")]
        [Authorize(Roles = RoleNames.Patient)]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Reschedule(int appointmentId, [FromBody] RescheduleAppointmentDto dto)
        {
            AppointmentDto appointment = await _appointmentService.RescheduleAsync(User.GetUserId(), appointmentId, dto);
            return Ok(appointment);
        }
    }
}