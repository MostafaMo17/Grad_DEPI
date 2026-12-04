using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Dtos
{
    // Body of POST and PUT /api/v1/doctor/vacations
    public class SaveDoctorVacationDto
    {
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }

        [StringLength(300)]
        public string? Reason { get; set; }
    }
}