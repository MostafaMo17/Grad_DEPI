using System;
using System.Collections.Generic;
using MediCare.Services.Enums;

namespace MediCare.Services.Dtos
{
    // One row in the admin doctors table.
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
        public DoctorApprovalStatus ApprovalStatus { get; set; }
    }

    // One row in the admin patients table.
    public class PatientListItemDto
    {
        public int PatientId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateOnly DateOfBirth { get; set; }
        public string Gender { get; set; } = string.Empty;
        public int AppointmentCount { get; set; }
    }

    // One row in the specializations list.
    public class SpecializationListItemDto
    {
        public int SpecializationId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int DoctorCount { get; set; }
    }

    // Body of POST api/v1/admin/specializations
    public class CreateSpecializationDto
    {
        public string Name { get; set; } = string.Empty;
    }

    // Body of POST api/v1/admin/doctors/{id}/reject
    public class RejectDoctorDto
    {
        public string Reason { get; set; } = string.Empty;
    }
}