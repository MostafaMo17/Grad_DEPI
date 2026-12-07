using System.Globalization;
using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// Booking an appointment in three stages: 1) choose a time, 2) add details, 3) review and confirm.
// The API checks everything (approved doctor, schedule, vacation, past time, free slot) when the patient confirms.
// 401 and 403 are not caught here: the global ApiExceptionFilter handles them.
[Authorize(Roles = AppRoles.Patient)]
public class BookingController : Controller
{
    private readonly AppointmentApiClient _appointmentClient;
    private readonly IMediCareApiClient _apiClient;

    public BookingController(AppointmentApiClient appointmentClient, IMediCareApiClient apiClient)
    {
        _appointmentClient = appointmentClient;
        _apiClient = apiClient;
    }

    // 1: the calendar with the doctor's free times
    [HttpGet]
    public async Task<IActionResult> Book(int doctorId)
    {
        if (doctorId <= 0)
        {
            TempData["AppointmentError"] = "Please choose a doctor first.";
            return RedirectToAction("Index", "PatientAppointments");
        }

        BookingSelectViewModel model = new BookingSelectViewModel
        {
            DoctorId = doctorId,
            Today = CairoTime.Today().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

        bool found = await PopulateDoctorAsync(model);

        if (!found)
        {
            TempData["AppointmentError"] = "The doctor was not found.";
            return RedirectToAction("Index", "PatientDoctors");
        }

        return View(model);
    }

    // The calendar asks for the free slots of the days 
    [HttpGet]
    public async Task<IActionResult> Slots(int doctorId, string? start, string? end)
    {
        if (!TryReadDate(start, out DateOnly from) || !TryReadDate(end, out DateOnly endExclusive))
        {
            return BadRequest(new { message = "The dates are not valid." });
        }

        DateOnly to = endExclusive.AddDays(-1);
        if (to < from)
        {
            to = from;
        }

        try
        {
            AvailabilityDto availability = await _appointmentClient.GetAvailabilityAsync(doctorId, from, to);

            List<object> events = new List<object>();
            foreach (AvailabilitySlotDto slot in availability.Slots)
            {
                events.Add(new
                {
                    title = "Available",
                    start = CairoTime.FromUtc(slot.StartDateTimeUtc).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
                    end = CairoTime.FromUtc(slot.EndDateTimeUtc).ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
                    extendedProps = new
                    {
                        startUtc = slot.StartDateTimeUtc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)
                    }
                });
            }

            return Json(events);
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            return StatusCode(ex.StatusCode, new { message = AppointmentDisplay.ErrorText(ex) });
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { message = "Cannot reach the API. Make sure MediCare.API is running." });
        }
    }

    // 2: reason and notes
    [HttpGet]
    public async Task<IActionResult> Details(int doctorId, DateTimeOffset? startUtc)
    {
        if (doctorId <= 0 || !startUtc.HasValue)
        {
            return BackToCalendar(doctorId, "Please choose a time first.");
        }

        BookingFormViewModel form = new BookingFormViewModel { DoctorId = doctorId, StartUtc = startUtc };
        await PopulateDoctorAsync(form);
        return View(form);
    }

    // The "Back" button 
    [HttpPost]
    [ActionName("Details")]
    public async Task<IActionResult> DetailsBack(BookingFormViewModel form)
    {
        if (form.DoctorId <= 0 || !form.StartUtc.HasValue)
        {
            return BackToCalendar(form.DoctorId, "Please choose a time first.");
        }

        await PopulateDoctorAsync(form);
        return View("Details", form);
    }

    // 3: review
    [HttpPost]
    public async Task<IActionResult> Review(BookingFormViewModel form)
    {
        if (form.DoctorId <= 0 || !form.StartUtc.HasValue)
        {
            return BackToCalendar(form.DoctorId, "Please choose a time first.");
        }

        await PopulateDoctorAsync(form);
        return View(form);
    }

    //  the API books the slot
    // the patient goes back to the calendar with the API's message
    [HttpPost]
    public async Task<IActionResult> Confirm(BookingFormViewModel form)
    {
        if (form.DoctorId <= 0 || !form.StartUtc.HasValue)
        {
            return BackToCalendar(form.DoctorId, "Please choose a time first.");
        }

        try
        {
            AppointmentDto appointment = await _appointmentClient.BookAsync(
                form.DoctorId, form.StartUtc.Value.UtcDateTime, form.Reason, form.Notes);

            return RedirectToAction(nameof(Confirmation), new { id = appointment.AppointmentId });
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["BookingError"] = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            TempData["BookingError"] = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return RedirectToAction(nameof(Book), new { doctorId = form.DoctorId });
    }

    // The booking was saved as a Pending request
    [HttpGet]
    public async Task<IActionResult> Confirmation(int id)
    {
        try
        {
            AppointmentDto appointment = await _appointmentClient.GetAppointmentAsync(id);
            return View(appointment);
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["AppointmentError"] = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            TempData["AppointmentError"] = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return RedirectToAction("Index", "PatientAppointments");
    }

    private IActionResult BackToCalendar(int doctorId, string message)
    {
        if (doctorId <= 0)
        {
            TempData["AppointmentError"] = message;
            return RedirectToAction("Index", "PatientAppointments");
        }

        TempData["BookingError"] = message;
        return RedirectToAction(nameof(Book), new { doctorId });
    }

    private async Task PopulateDoctorAsync(BookingFormViewModel model)
    {
        MediCare.Web.Models.Api.DoctorApiDto? doctor = await GetBookingDoctorAsync(model.DoctorId);
        model.DoctorName = doctor?.FullName ?? "Doctor #" + model.DoctorId;
        model.Specialization = doctor?.Specialization ?? string.Empty;
    }

    private async Task<bool> PopulateDoctorAsync(BookingSelectViewModel model)
    {
        MediCare.Web.Models.Api.DoctorApiDto? doctor = await GetBookingDoctorAsync(model.DoctorId);
        model.DoctorName = doctor?.FullName ?? "Doctor #" + model.DoctorId;
        model.Specialization = doctor?.Specialization ?? string.Empty;
        model.Location = doctor?.Location ?? string.Empty;
        return doctor != null;
    }

    private async Task<MediCare.Web.Models.Api.DoctorApiDto?> GetBookingDoctorAsync(int doctorId)
    {
        try
        {
            return await _apiClient.GetApprovedDoctorAsync(doctorId);
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            return null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    private static bool TryReadDate(string? text, out DateOnly date)
    {
        date = default;

        if (string.IsNullOrEmpty(text) || text.Length < 10)
        {
            return false;
        }

        return DateOnly.TryParseExact(text.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
