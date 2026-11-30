using MediCare.Web.Models.Api;

namespace MediCare.Web.ViewModels;

// The patient's appointment list page
public class PatientAppointmentsListViewModel
{
    // The filters the patient chose (the API filtering)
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

    // Set when the list could not be loaded
    public string? LoadError { get; set; }
}

// The free slots of day
public class SlotDayViewModel
{
    public DateOnly Date { get; set; }
    public List<AvailabilitySlotDto> Slots { get; set; } = new List<AvailabilitySlotDto>();
}

// The "choose a new time" page
public class RescheduleViewModel
{
    public AppointmentDto Appointment { get; set; } = new AppointmentDto();

    public DateOnly RangeStart { get; set; }
    public DateOnly RangeEnd { get; set; }
    public DateOnly PreviousStart { get; set; }
    public DateOnly NextStart { get; set; }
    public bool CanGoPrevious { get; set; }

    // Only the days that have free slots
    public List<SlotDayViewModel> Days { get; set; } = new List<SlotDayViewModel>();

    public string? LoadError { get; set; }
}