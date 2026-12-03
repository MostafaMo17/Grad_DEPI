namespace MediCare.Services.Dtos
{
    public class PrescriptionDto
    {
        public int PrescriptionId { get; set; }
        public int MedicalRecordId { get; set; }
        public int VersionNumber { get; set; }
        public bool IsCurrent { get; set; }
        public string? Notes { get; set; }
        public DateTime IssuedAtUtc { get; set; }
        public List<PrescriptionItemDto> Items { get; set; } = new();
    }
}