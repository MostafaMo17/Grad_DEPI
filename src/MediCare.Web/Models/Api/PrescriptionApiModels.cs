using System;
using System.Collections.Generic;

namespace MediCare.Web.Models.Api;

public class PrescriptionItemApiDto
{
    public int PrescriptionItemId { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string Dose { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string? Instructions { get; set; }
}

public class PrescriptionApiDto
{
    public int PrescriptionId { get; set; }
    public int MedicalRecordId { get; set; }
    public int VersionNumber { get; set; }
    public bool IsCurrent { get; set; }
    public string? Notes { get; set; }
    public DateTime IssuedAtUtc { get; set; }
    public List<PrescriptionItemApiDto> Items { get; set; } = new();
}

public class CreatePrescriptionItemRequestDto
{
    public string MedicationName { get; set; } = string.Empty;
    public string Dose { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string? Instructions { get; set; }
}

public class CreatePrescriptionRequestDto
{
    public int MedicalRecordId { get; set; }
    public string? Notes { get; set; }
    public List<CreatePrescriptionItemRequestDto> Items { get; set; } = new();
}