using System.Threading.Tasks;
using MediCare.Web.Models.Api;
using MediCare.Web.Services;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// The notifications of the logged in user
// All the data comes from the API, The browser never receives the API's JWT
[Authorize]
public class NotificationsController : Controller
{
    private const int PageSize = 20;

    private readonly IMediCareApiClient _api;
    public NotificationsController(IMediCareApiClient api)
    {
        _api = api;
    }

    // Pages 

    [HttpGet]
    public async Task<IActionResult> Index(bool unreadOnly = false, int page = 1)
    {
        if (page < 1)
        {
            page = 1;
        }

        Task<PagedResultDto<NotificationDto>> resultTask = _api.GetNotificationsAsync(unreadOnly, page, PageSize);
        Task<int> unreadCountTask = _api.GetUnreadCountAsync();
        Task<PagedResultDto<NotificationDto>> allNotificationsTask = unreadOnly
            ? _api.GetNotificationsAsync(false, 1, 1)
            : resultTask;

        await Task.WhenAll(resultTask, unreadCountTask, allNotificationsTask);
        PagedResultDto<NotificationDto> result = await resultTask;
        PagedResultDto<NotificationDto> allNotifications = await allNotificationsTask;

        NotificationsViewModel model = new NotificationsViewModel();
        model.Items = result.Items;
        model.Page = result.Page;
        model.PageSize = result.PageSize;
        model.TotalCount = allNotifications.TotalCount;
        model.FilteredCount = result.TotalCount;
        model.UnreadCount = await unreadCountTask;
        model.UnreadOnly = unreadOnly;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> MarkRead(int id, bool unreadOnly = false, int page = 1)
    {
        try
        {
            await _api.MarkNotificationAsReadAsync(id);
        }
        catch (ApiException ex)
        {
            // the notification does not exist or is not yours
            if (ex.StatusCode != 404)
            {
                throw;
            }
        }

        return RedirectToAction(nameof(Index), new { unreadOnly, page });
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead()
    {
        await _api.MarkAllNotificationsAsReadAsync();
        return RedirectToAction(nameof(Index));
    }

    //  JSON for notifications.js (the bell and the live connection) 

    [HttpGet]
    public async Task<IActionResult> UnreadCount()
    {
        int count = await _api.GetUnreadCountAsync();
        return Json(new { count });
    }

    // Gives the browser the SHORT token (5 minutes) for the real time hub
    // The user's normal API token never leaves the server: this method calls the API with it and returns only the short one
    [HttpGet]
    public async Task<IActionResult> HubToken()
    {
        Response.Headers["Cache-Control"] = "no-store";

        HubTokenDto result = await _api.GetHubTokenAsync();
        return Json(new { token = result.Token });
    }
}
