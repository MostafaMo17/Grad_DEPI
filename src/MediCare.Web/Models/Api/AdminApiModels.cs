using System;

namespace MediCare.Web.Models.Api;

public class DoctorListItemDto
{
    public int DoctorId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public int? YearsOfExperience { get; set; }
    public decimal ConsultationFee { get; set; }
    public string? Location { get; set; }
    public string ApprovalStatus { get; set; } = string.Empty;
}

public class PatientListItemDto
{
    public int PatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public int AppointmentCount { get; set; }
}

public class SpecializationListItemDto
{
    public int SpecializationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DoctorCount { get; set; }
}

public class SpecializationOptionDto
{
    public int SpecializationId { get; set; }
    public string Name { get; set; } = string.Empty;
}