using MediCare.Services.Dtos;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MediCare.API.Controllers
{
    [ApiController]
    [Route("api/v1/prescriptions")]
    [Authorize]
    public class PrescriptionsController : ControllerBase
    {
        private readonly IPrescriptionService _prescriptionService;

        public PrescriptionsController(IPrescriptionService prescriptionService)
        {
            _prescriptionService = prescriptionService;
        }

        [HttpPost]
        [Authorize(Policy = "ApprovedDoctor")]
        [ProducesResponseType(typeof(PrescriptionDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateVersion([FromBody] CreatePrescriptionDto dto)
        {
            int userId = GetCurrentUserId();
            bool isDoctor = User.IsInRole(RoleNames.Doctor);
            PrescriptionDto created = await _prescriptionService.CreatePrescriptionVersionAsync(dto, userId, isDoctor);
            return CreatedAtAction(nameof(GetById), new { id = created.PrescriptionId }, created);
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ClinicalAccess")]
        [ProducesResponseType(typeof(PrescriptionDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            int userId = GetCurrentUserId();
            string role = GetCurrentRole();
            PrescriptionDto prescription = await _prescriptionService.GetByIdAsync(id, userId, role);
            return Ok(prescription);
        }

        [HttpGet("medical-record/{medicalRecordId:int}")]
        [Authorize(Policy = "ClinicalAccess")]
        [ProducesResponseType(typeof(IEnumerable<PrescriptionDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetByMedicalRecordId([FromRoute] int medicalRecordId)
        {
            int userId = GetCurrentUserId();
            string role = GetCurrentRole();
            IEnumerable<PrescriptionDto> prescriptions = await _prescriptionService.GetByMedicalRecordIdAsync(medicalRecordId, userId, role);
            return Ok(prescriptions);
        }

        [HttpGet("medical-record/{medicalRecordId:int}/current")]
        [Authorize(Policy = "ClinicalAccess")]
        [ProducesResponseType(typeof(PrescriptionDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCurrentByMedicalRecordId([FromRoute] int medicalRecordId)
        {
            int userId = GetCurrentUserId();
            string role = GetCurrentRole();
            PrescriptionDto? prescription = await _prescriptionService.GetCurrentByMedicalRecordIdAsync(medicalRecordId, userId, role);
            if (prescription == null)
            {
                return NotFound();
            }
            return Ok(prescription);
        }

        private int GetCurrentUserId()
        {
            string? value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return int.Parse(value!);
        }

        private string GetCurrentRole()
        {
            return User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        }
    }
}