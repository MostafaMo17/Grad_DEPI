using System;
using MediCare.Web.Models.Api;

namespace MediCare.Web.Models;

public class AdminDoctorsViewModel
{
    public string Status { get; set; } = "Pending";
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public string? ErrorMessage { get; set; }
    public PagedResultDto<DoctorListItemDto> Result { get; set; } = new();

    public int TotalPages => Result.PageSize == 0
        ? 1
        : (int)Math.Ceiling(Result.TotalCount / (double)Result.PageSize);
}

public class AdminPatientsViewModel
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public string? ErrorMessage { get; set; }
    public PagedResultDto<PatientListItemDto> Result { get; set; } = new();

    public int TotalPages => Result.PageSize == 0
        ? 1
        : (int)Math.Ceiling(Result.TotalCount / (double)Result.PageSize);
}

public class AdminSpecializationsViewModel
{
    public string? ErrorMessage { get; set; }
    public List<SpecializationListItemDto> Items { get; set; } = new();
}