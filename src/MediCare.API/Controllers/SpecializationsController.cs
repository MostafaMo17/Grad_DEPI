using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers
{
    // Public list used by the doctor registration form. Doctors only choose a
    // specialization; creating new ones stays an Admin-only operation.
    [ApiController]
    [Route("api/v1/specializations")]
    [AllowAnonymous]
    public class SpecializationsController : ControllerBase
    {
        private readonly ISpecializationService _specializationService;

        public SpecializationsController(ISpecializationService specializationService)
        {
            _specializationService = specializationService;
        }

        // GET api/v1/specializations
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var specializations = await _specializationService.GetAllAsync();

            return Ok(specializations.Select(s => new SpecializationOptionDto
            {
                SpecializationId = s.SpecializationId,
                Name = s.Name
            }));
        }
    }
}
