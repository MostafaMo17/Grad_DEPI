namespace MediCare.Services.Dtos
{
    // Public read-only shape used by the doctor registration form.
    public class SpecializationOptionDto
    {
        public int SpecializationId { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
