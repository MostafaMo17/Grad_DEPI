using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.Models.Api;

// Read-only projection returned by the medical-record API.
public class MedicalRecordApiDto
{
    public int MedicalRecordId { get; set; }
    public int AppointmentId { get; set; }

    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;

    public string Symptoms { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string TreatmentNotes { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }

    public List<PrescriptionApiDto> Prescriptions { get; set; } = new();
}

public class CreateMedicalRecordRequestDto
{
    public int AppointmentId { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Symptoms { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string TreatmentNotes { get; set; } = string.Empty;
}

public class UpdateMedicalRecordRequestDto
{
    [Required]
    [MaxLength(1000)]
    public string Symptoms { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Diagnosis { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string TreatmentNotes { get; set; } = string.Empty;
}
