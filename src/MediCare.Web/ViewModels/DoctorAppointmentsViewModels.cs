using System.ComponentModel.DataAnnotations;
using MediCare.Web.Models.Api;

namespace MediCare.Web.ViewModels;

// The doctor's appointment list page
public class DoctorAppointmentsListViewModel
{
    // The filters the doctor chose (the API does the filtering)
    public string? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public bool OldestFirst { get; set; }

    public List<AppointmentDto> Items { get; set; } = new List<AppointmentDto>();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; }
    public int TotalCount { get; set; }

    public int TotalPages
    {
        get
        {
            if (PageSize <= 0)
            {
                return 1;
            }

            int pages = (TotalCount + PageSize - 1) / PageSize;
            if (pages < 1)
            {
                return 1;
            }

            return pages;
        }
    }

    public string? LoadError { get; set; }
}

// One day of the week view
public class DoctorWeekDayViewModel
{
    public DateOnly Date { get; set; }
    public bool IsToday { get; set; }
    public List<AppointmentDto> Appointments { get; set; } = new List<AppointmentDto>();
}

// The week calendar  view
public class DoctorWeekViewModel
{
    public DateOnly WeekStart { get; set; }
    public DateOnly WeekEnd { get; set; }
    public DateOnly PreviousWeekStart { get; set; }
    public DateOnly NextWeekStart { get; set; }
    public List<DoctorWeekDayViewModel> Days { get; set; } = new List<DoctorWeekDayViewModel>();

    // True when the week has more appointments than it could load
    public bool IsPartial { get; set; }
    public string? LoadError { get; set; }
}

// mUST BE a reason 
public class RejectAppointmentFormViewModel
{
    [Required(ErrorMessage = "Please write the reason.")]
    public string? Reason { get; set; }
}