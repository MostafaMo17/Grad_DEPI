using MediCare.Web.Models.Api;

namespace MediCare.Web.ViewModels;

public sealed class PatientDoctorsListViewModel
{
    public List<DoctorApiDto> Doctors { get; set; } = new();
    public string? Search { get; set; }
    public string? LoadError { get; set; }
}

public sealed class PatientDoctorDetailsViewModel
{
    public DoctorApiDto Doctor { get; set; } = new();
    public string? LoadError { get; set; }
}
