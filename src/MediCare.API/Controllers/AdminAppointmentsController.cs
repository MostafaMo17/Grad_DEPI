using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers
{
    [ApiController]
    [Route("api/v1/admin/appointments")]
    [Authorize(Roles = RoleNames.Admin)]
    public class AdminAppointmentsController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public AdminAppointmentsController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        // GET api/v1/admin/appointments?doctorId=7&status=Pending&from=2026-12-01&to=2026-12-31&page=1&pageSize=20
        [HttpGet]
        [ProducesResponseType(typeof(PagedResultDto<AppointmentDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll([FromQuery] AdminAppointmentQueryDto query)
        {
            PagedResultDto<AppointmentDto> result = await _appointmentService.GetAllAppointmentsAsync(query);
            return Ok(result);
        }
    }
}