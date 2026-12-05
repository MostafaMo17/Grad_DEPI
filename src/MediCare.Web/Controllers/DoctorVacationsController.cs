using MediCare.Web.Models;
using MediCare.Web.Services;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// Actions of the Time Off section, The section itself lives in the DoctorSchedule/Edit page
[Authorize(Policy = "ApprovedDoctor")]
public class DoctorVacationsController : Controller
{
    private readonly AppointmentApiClient _appointmentClient;

    public DoctorVacationsController(AppointmentApiClient appointmentClient)
    {
        _appointmentClient = appointmentClient;
    }

    [HttpPost]
    public async Task<IActionResult> Create(TimeOffFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            TempData["TimeOffError"] = "Please choose both dates.";
            return BackToSchedule();
        }

        try
        {
            await _appointmentClient.CreateVacationAsync(form.StartDate!.Value, form.EndDate!.Value, form.Reason);
            TempData["TimeOffSuccess"] = "Time off added.";
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["TimeOffError"] = GetMessage(ex);
        }
        catch (HttpRequestException)
        {
            TempData["TimeOffError"] = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return BackToSchedule();
    }

    [HttpPost]
    public async Task<IActionResult> Update(int id, TimeOffFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            TempData["TimeOffError"] = "Please choose both dates.";
            return BackToSchedule();
        }

        try
        {
            await _appointmentClient.UpdateVacationAsync(id, form.StartDate!.Value, form.EndDate!.Value, form.Reason);
            TempData["TimeOffSuccess"] = "Time off updated.";
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["TimeOffError"] = GetMessage(ex);
        }
        catch (HttpRequestException)
        {
            TempData["TimeOffError"] = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return BackToSchedule();
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _appointmentClient.DeleteVacationAsync(id);
            TempData["TimeOffSuccess"] = "Time off deleted.";
        }
        catch (ApiException ex) when (ex.StatusCode != 401 && ex.StatusCode != 403)
        {
            TempData["TimeOffError"] = GetMessage(ex);
        }
        catch (HttpRequestException)
        {
            TempData["TimeOffError"] = "Cannot reach the API. Make sure MediCare.API is running.";
        }

        return BackToSchedule();
    }

    private IActionResult BackToSchedule()
    {
        return RedirectToAction("Edit", "DoctorSchedule");
    }

    // The API sends field messages for input errors
    // 401 and 403 are not caught here: the global ApiExceptionFilter handles them
    private static string GetMessage(ApiException ex)
    {
        if (ex.Errors != null)
        {
            foreach (string[] messages in ex.Errors.Values)
            {
                if (messages.Length > 0)
                {
                    return messages[0];
                }
            }
        }

        return ex.Message;
    }
}