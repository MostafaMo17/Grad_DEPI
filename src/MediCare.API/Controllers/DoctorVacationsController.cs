using MediCare.API.Extensions;
using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers
{
    [ApiController]
    [Route("api/v1/doctor/vacations")]
    [Authorize(Policy = "ApprovedDoctor")]
    public class DoctorVacationsController : ControllerBase
    {
        private readonly IDoctorVacationService _vacationService;

        public DoctorVacationsController(IDoctorVacationService vacationService)
        {
            _vacationService = vacationService;
        }

        // GET api/v1/doctor/vacations
        [HttpGet]
        [ProducesResponseType(typeof(List<DoctorVacationDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMyVacations()
        {
            List<DoctorVacationDto> vacations = await _vacationService.GetMyVacationsAsync(User.GetUserId());
            return Ok(vacations);
        }

        // POST api/v1/doctor/vacations
        // 409 if the period overlaps a Confirmed appointment 
        [HttpPost]
        [ProducesResponseType(typeof(DoctorVacationDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create([FromBody] SaveDoctorVacationDto dto)
        {
            DoctorVacationDto vacation = await _vacationService.CreateAsync(User.GetUserId(), dto);
            return StatusCode(StatusCodes.Status201Created, vacation);
        }

        // PUT api/v1/doctor/vacations/5
        [HttpPut("{vacationId:int}")]
        [ProducesResponseType(typeof(DoctorVacationDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Update(int vacationId, [FromBody] SaveDoctorVacationDto dto)
        {
            DoctorVacationDto vacation = await _vacationService.UpdateAsync(User.GetUserId(), vacationId, dto);
            return Ok(vacation);
        }

        // DELETE api/v1/doctor/vacations/5
        [HttpDelete("{vacationId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Delete(int vacationId)
        {
            await _vacationService.DeleteAsync(User.GetUserId(), vacationId);
            return NoContent();
        }
    }
}