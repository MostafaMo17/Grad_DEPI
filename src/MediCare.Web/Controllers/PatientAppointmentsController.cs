using System.Globalization;
using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// The patient's appointments: list, details, cancel and reschedule
// The API makes every check (24 hour rule, free slot), mvc only show it
// 401 and 403 in the ApiExceptionFilter
[Authorize(Roles = AppRoles.Patient)]
public class PatientAppointmentsController : Controller
{
    private const int ListPageSize = 20;
    private const int RescheduleDays = 14;

    private readonly AppointmentApiClient _appointmentClient;
    private readonly MedicalRecordApiClient _medicalRecordApiClient;

    public PatientAppointmentsController(
        AppointmentApiClient appointmentClient,
        MedicalRecordApiClient medicalRecordApiClient)
    {
        _appointmentClient = appointmentClient;
        _medicalRecordApiClient = medicalRecordApiClient;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? status, DateOnly? from, DateOnly? to, bool oldestFirst = false, int page = 1)
    {
        PatientAppointmentsListViewModel model = new PatientAppointmentsListViewModel
        {
            Status = status,
            From = from,
            To = to,
            OldestFirst = oldestFirst,
            Page = page,
            PageSize = ListPageSize
        };

        try
        {
            PagedResultDto<AppointmentDto> result = await _appointmentClient.GetMyAppointmentsAsync(
                status, from, to, oldestFirst, page, ListPageSize);

            model.Items = result.Items;
            model.Page = result.Page;
            model.PageSize = result.PageSize;
            model.TotalCount = result.TotalCount;
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            model.LoadError = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            model.LoadError = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            AppointmentDto appointment = await _appointmentClient.GetAppointmentAsync(id);

            MedicalRecordApiDto? record = await _medicalRecordApiClient
                .GetByAppointmentIdAsync(id);
            ViewBag.MedicalRecord = record;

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

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        try
        {
            await _appointmentClient.CancelAsync(id);
            TempData["AppointmentSuccess"] = "The appointment was cancelled.";
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["AppointmentError"] = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            TempData["AppointmentError"] = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // Shows the doctor's free slots for 14 days so the patient can pick a new time
    [HttpGet]
    public async Task<IActionResult> Reschedule(int id, DateOnly? start)
    {
        AppointmentDto appointment;

        try
        {
            appointment = await _appointmentClient.GetAppointmentAsync(id);
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["AppointmentError"] = AppointmentDisplay.ErrorText(ex);
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException)
        {
            TempData["AppointmentError"] = "Cannot reach the API. Make sure MediCare.API is running.";
            return RedirectToAction(nameof(Index));
        }

        DateOnly today = CairoTime.Today();
        DateOnly rangeStart = start ?? today;
        if (rangeStart < today)
        {
            rangeStart = today; // there is nothing to book in the past
        }

        RescheduleViewModel model = new RescheduleViewModel
        {
            Appointment = appointment,
            RangeStart = rangeStart,
            RangeEnd = rangeStart.AddDays(RescheduleDays - 1),
            PreviousStart = rangeStart.AddDays(-RescheduleDays),
            NextStart = rangeStart.AddDays(RescheduleDays),
            CanGoPrevious = rangeStart > today
        };

        if (!appointment.CanReschedule)
        {
            return View(model);
        }

        try
        {
            AvailabilityDto availability = await _appointmentClient.GetAvailabilityAsync(
                appointment.DoctorId, model.RangeStart, model.RangeEnd);

            foreach (AvailabilitySlotDto slot in availability.Slots)
            {
                DateOnly day = CairoTime.DateOf(slot.StartDateTimeUtc);
                SlotDayViewModel? dayModel = model.Days.LastOrDefault();

                if (dayModel == null || dayModel.Date != day)
                {
                    dayModel = new SlotDayViewModel { Date = day };
                    model.Days.Add(dayModel);
                }

                dayModel.Slots.Add(slot);
            }
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            model.LoadError = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            model.LoadError = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return View(model);
    }

    // The patient chose a slot
    [ActionName("Reschedule")]
    public async Task<IActionResult> RescheduleConfirmed(int id, DateTimeOffset? newStart)
    {
        if (!newStart.HasValue)
        {
            TempData["AppointmentError"] = "Please choose a new time.";
            return RedirectToAction(nameof(Reschedule), new { id });
        }

        try
        {
            await _appointmentClient.RescheduleAsync(id, newStart.Value.UtcDateTime);
            TempData["AppointmentSuccess"] = "The appointment was moved to the new time.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["AppointmentError"] = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            TempData["AppointmentError"] = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return RedirectToAction(nameof(Reschedule), new { id });
    }
}