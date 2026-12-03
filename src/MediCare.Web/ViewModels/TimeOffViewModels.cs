using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.ViewModels;

public class TimeOffItemViewModel
{
    public int VacationId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Reason { get; set; }
}

// The whole Time Off section of the schedule page
public class TimeOffViewModel
{
    public List<TimeOffItemViewModel> Items { get; set; } = new List<TimeOffItemViewModel>();

    // Set when the list could not be loaded
    public string? LoadError { get; set; }
}


public class TimeOffFormViewModel
{
    [Required(ErrorMessage = "Please choose the start date.")]
    public DateOnly? StartDate { get; set; }

    [Required(ErrorMessage = "Please choose the end date.")]
    public DateOnly? EndDate { get; set; }

    public string? Reason { get; set; }
}