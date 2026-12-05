
using MediCare.Web.Models;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using MedicalRecordDto = MediCare.Services.Dtos.MedicalRecordDto;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// The doctor appointments: list, week view, details and the decisions
// The API makes every decision and every check
// 401 and 403 the global ApiExceptionFilter handle it
[Authorize(Roles = AppRoles.Doctor)]
public class DoctorAppointmentsController : Controller
{
    private const int ListPageSize = 20;
    private const int WeekPageSize = 100; // the API maximum

    private readonly AppointmentApiClient _appointmentClient;
    private readonly MedicalRecordsApiClient _medicalRecordsClient;

    public DoctorAppointmentsController(
        AppointmentApiClient appointmentClient,
        MedicalRecordsApiClient medicalRecordsClient)
    {
        _appointmentClient = appointmentClient;
        _medicalRecordsClient = medicalRecordsClient;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? status,
        DateOnly? from,
        DateOnly? to,
        bool oldestFirst = false,
        int page = 1)
    {
        DoctorAppointmentsListViewModel model = new DoctorAppointmentsListViewModel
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
            PagedResultDto<AppointmentDto> result =
                await _appointmentClient.GetMyAppointmentsAsync(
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

    // The week view
    [HttpGet]
    public async Task<IActionResult> Week(DateOnly? start)
    {
        DateOnly weekStart = GetMonday(start ?? CairoTime.Today());
        DateOnly weekEnd = weekStart.AddDays(6);
        DateOnly today = CairoTime.Today();

        DoctorWeekViewModel model = new DoctorWeekViewModel
        {
            WeekStart = weekStart,
            WeekEnd = weekEnd,
            PreviousWeekStart = weekStart.AddDays(-7),
            NextWeekStart = weekStart.AddDays(7)
        };

        for (int i = 0; i < 7; i++)
        {
            DateOnly date = weekStart.AddDays(i);
            model.Days.Add(new DoctorWeekDayViewModel
            {
                Date = date,
                IsToday = date == today
            });
        }

        try
        {
            PagedResultDto<AppointmentDto> result =
                await _appointmentClient.GetMyAppointmentsAsync(
                    null, weekStart, weekEnd, true, 1, WeekPageSize);

            foreach (AppointmentDto appointment in result.Items)
            {
                DateOnly day = CairoTime.DateOf(appointment.StartDateTimeUtc);

                foreach (DoctorWeekDayViewModel dayModel in model.Days)
                {
                    if (dayModel.Date == day)
                    {
                        dayModel.Appointments.Add(appointment);
                        break;
                    }
                }
            }

            model.IsPartial = result.TotalCount > result.Items.Count;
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
            AppointmentDto appointment =
                await _appointmentClient.GetAppointmentAsync(id);

            MedicalRecordDto? medicalRecord =
                await _medicalRecordsClient.GetByAppointmentIdAsync(id);

            ViewBag.MedicalRecord = medicalRecord;

            return View(appointment);
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["AppointmentError"] = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            TempData["AppointmentError"] =
                "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Confirm(int id)
    {
        try
        {
            await _appointmentClient.ConfirmAsync(id);
            TempData["AppointmentSuccess"] = "The appointment was confirmed.";
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["AppointmentError"] = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            TempData["AppointmentError"] =
                "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Reject(
        int id,
        RejectAppointmentFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            TempData["AppointmentError"] =
                "Please write the reason for rejecting the appointment.";

            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _appointmentClient.RejectAsync(id, form.Reason!);
            TempData["AppointmentSuccess"] = "The appointment was rejected.";
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["AppointmentError"] = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            TempData["AppointmentError"] =
                "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int id)
    {
        try
        {
            await _appointmentClient.CompleteAsync(id);
            TempData["AppointmentSuccess"] =
                "The appointment was marked as completed.";
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["AppointmentError"] = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            TempData["AppointmentError"] =
                "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> NoShow(int id)
    {
        try
        {
            await _appointmentClient.NoShowAsync(id);
            TempData["AppointmentSuccess"] =
                "The appointment was marked as no-show.";
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["AppointmentError"] = AppointmentDisplay.ErrorText(ex);
        }
        catch (HttpRequestException)
        {
            TempData["AppointmentError"] =
                "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // The Monday of the week that contains this date
    private static DateOnly GetMonday(DateOnly date)
    {
        int daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-daysSinceMonday);
    }
}
