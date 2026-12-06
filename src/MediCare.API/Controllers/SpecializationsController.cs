using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.API.Controllers
{
    [Route("api/v1/specializations")]
    [ApiController]
    public class SpecializationsController : ControllerBase
    {
        private readonly ISpecializationService _specializationService;

        public SpecializationsController(
            ISpecializationService specializationService)
        {
            _specializationService = specializationService;
        }

        // GET: api/v1/specializations
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var specializations =
                await _specializationService.GetAllAsync();

            return Ok(specializations);
        }
    }
}