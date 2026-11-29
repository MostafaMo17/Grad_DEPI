namespace MediCare.Services.Dtos
{
    // One vacation period returned, Dates are Cairo calendar dates (yyyy-MM-dd)
    public class DoctorVacationDto
    {
        public int VacationId { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public string? Reason { get; set; }
    }
}