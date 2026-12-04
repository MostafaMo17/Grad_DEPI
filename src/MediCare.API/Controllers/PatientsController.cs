    using MediCare.Services.Dtos;
    using MediCare.Services.Interfaces;
    using MediCare.Services.Security;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using System.Security.Claims;

    namespace MediCare.API.Controllers
    {
        [ApiController]
        [Route("api/v1/patients")]
        [Authorize]
        public class PatientsController : ControllerBase
        {
            private readonly IPatientService _patientService;

            public PatientsController(IPatientService patientService)
            {
                _patientService = patientService;
            }

            [HttpGet("me")]
            [Authorize(Roles = RoleNames.Patient)]
            [ProducesResponseType(typeof(PatientProfileDto), StatusCodes.Status200OK)]
            public async Task<IActionResult> GetMyProfile()
            {
                int userId = GetCurrentUserId();
                PatientProfileDto profile = await _patientService.GetProfileByUserIdAsync(userId);
                return Ok(profile);
            }

            [HttpPut("me")]
            [Authorize(Roles = RoleNames.Patient)]
            [ProducesResponseType(typeof(PatientProfileDto), StatusCodes.Status200OK)]
            public async Task<IActionResult> UpdateMyProfile([FromBody] UpdatePatientProfileDto dto)
            {
                int userId = GetCurrentUserId();
                PatientProfileDto updated = await _patientService.UpdateProfileByUserIdAsync(userId, dto);
                return Ok(updated);
            }

            [HttpGet("{patientId:int}")]
            [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Doctor}")]
            [ProducesResponseType(typeof(PatientProfileDto), StatusCodes.Status200OK)]
            public async Task<IActionResult> GetById([FromRoute] int patientId)
            {
                int callerUserId = GetCurrentUserId();
                bool isAdmin = User.IsInRole(RoleNames.Admin);
                PatientProfileDto profile = await _patientService.GetProfileForStaffAsync(patientId, callerUserId, isAdmin);
                return Ok(profile);
            }

            private int GetCurrentUserId()
            {
                string? value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
                return int.Parse(value!);
            }
        }
    }