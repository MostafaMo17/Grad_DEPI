using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediCare.Web.Models.Api;

namespace MediCare.Web.Services;

// Talks to the appointment endpoints of MediCare.API: appointments, availability and doctor time off.
// It has no business rules: the API decides everything and we only show its answer.
// The login token is added by BearerTokenHandler.
public class AppointmentApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;

    public AppointmentApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    //  Availability 

    // from / to are Cairo dates (both included), the API allows at most 31 days
    public Task<AvailabilityDto> GetAvailabilityAsync(int doctorId, DateOnly from, DateOnly to)
    {
        string url = "doctors/" + doctorId + "/availability?from=" + FormatDate(from) + "&to=" + FormatDate(to);
        return SendAsync<AvailabilityDto>(HttpMethod.Get, url, null);
    }

    //  Appointments 

    public Task<AppointmentDto> BookAsync(int doctorId, DateTime startUtc, string? reason, string? notes)
    {
        object body = new
        {
            doctorId,
            startDateTimeUtc = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc),
            reason,
            notes
        };

        return SendAsync<AppointmentDto>(HttpMethod.Post, "appointments", body);
    }

    // The patient's own appointments, or the doctor's assigned ones (the API decides from the login)
    public Task<PagedResultDto<AppointmentDto>> GetMyAppointmentsAsync(
        string? status, DateOnly? from, DateOnly? to, bool ascending, int page, int pageSize)
    {
        List<string> parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(status))
        {
            parts.Add("status=" + Uri.EscapeDataString(status));
        }

        if (from.HasValue)
        {
            parts.Add("from=" + FormatDate(from.Value));
        }

        if (to.HasValue)
        {
            parts.Add("to=" + FormatDate(to.Value));
        }

        parts.Add("ascending=" + (ascending ? "true" : "false"));
        parts.Add("page=" + page);
        parts.Add("pageSize=" + pageSize);

        string url = "appointments/me?" + string.Join("&", parts);
        return SendAsync<PagedResultDto<AppointmentDto>>(HttpMethod.Get, url, null);
    }

    // Admin: every appointment in the clinic (GET api/v1/admin/appointments)
    // status / from / to are optional, from and to are Cairo dates
    public Task<PagedResultDto<AppointmentDto>> GetAdminAppointmentsAsync(
        string? status, DateOnly? from, DateOnly? to, bool ascending, int page, int pageSize)
    {
        List<string> parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(status))
        {
            parts.Add("status=" + Uri.EscapeDataString(status));
        }

        if (from.HasValue)
        {
            parts.Add("from=" + FormatDate(from.Value));
        }

        if (to.HasValue)
        {
            parts.Add("to=" + FormatDate(to.Value));
        }

        parts.Add("ascending=" + (ascending ? "true" : "false"));
        parts.Add("page=" + page);
        parts.Add("pageSize=" + pageSize);

        string url = "admin/appointments?" + string.Join("&", parts);
        return SendAsync<PagedResultDto<AppointmentDto>>(HttpMethod.Get, url, null);
    }

    public Task<AppointmentDto> GetAppointmentAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(HttpMethod.Get, "appointments/" + appointmentId, null);
    }

    public Task<AppointmentDto> CancelAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(HttpMethod.Post, "appointments/" + appointmentId + "/cancel", null);
    }

    public Task<AppointmentDto> RescheduleAsync(int appointmentId, DateTime newStartUtc)
    {
        object body = new { newStartDateTimeUtc = DateTime.SpecifyKind(newStartUtc, DateTimeKind.Utc) };
        return SendAsync<AppointmentDto>(HttpMethod.Post, "appointments/" + appointmentId + "/reschedule", body);
    }

    public Task<AppointmentDto> ConfirmAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(HttpMethod.Post, "appointments/" + appointmentId + "/confirm", null);
    }

    public Task<AppointmentDto> RejectAsync(int appointmentId, string reason)
    {
        object body = new { reason };
        return SendAsync<AppointmentDto>(HttpMethod.Post, "appointments/" + appointmentId + "/reject", body);
    }

    public Task<AppointmentDto> CompleteAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(HttpMethod.Post, "appointments/" + appointmentId + "/complete", null);
    }

    public Task<AppointmentDto> NoShowAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(HttpMethod.Post, "appointments/" + appointmentId + "/no-show", null);
    }

    //  Doctor time off (vacations) 

    public Task<List<DoctorVacationDto>> GetVacationsAsync()
    {
        return SendAsync<List<DoctorVacationDto>>(HttpMethod.Get, "doctor/vacations", null);
    }

    public Task<DoctorVacationDto> CreateVacationAsync(DateOnly startDate, DateOnly endDate, string? reason)
    {
        object body = new { startDate, endDate, reason };
        return SendAsync<DoctorVacationDto>(HttpMethod.Post, "doctor/vacations", body);
    }

    public Task<DoctorVacationDto> UpdateVacationAsync(int vacationId, DateOnly startDate, DateOnly endDate, string? reason)
    {
        object body = new { startDate, endDate, reason };
        return SendAsync<DoctorVacationDto>(HttpMethod.Put, "doctor/vacations/" + vacationId, body);
    }

    public Task DeleteVacationAsync(int vacationId)
    {
        return SendAsync(HttpMethod.Delete, "doctor/vacations/" + vacationId, null);
    }

    //  helpers 

    private static string FormatDate(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    // For calls that return a JSON body
    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body)
    {
        using HttpResponseMessage response = await SendRawAsync(method, url, body);

        T? result = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        if (result == null)
        {
            throw new ApiException(500, "The server returned an empty answer.");
        }

        return result;
    }

    // For calls that return nothing (204)
    private async Task SendAsync(HttpMethod method, string url, object? body)
    {
        using HttpResponseMessage response = await SendRawAsync(method, url, body);
    }

    // Sends the request, Any answer that is not a success becomes an ApiException with the API's own message
    private async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string url, object? body)
    {
        using HttpRequestMessage request = new HttpRequestMessage(method, url);

        if (body != null)
        {
            request.Content = new StringContent(
                JsonSerializer.Serialize(body, body.GetType(), JsonOptions),
                Encoding.UTF8,
                "application/json");
        }

        HttpResponseMessage response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            ApiException exception = await CreateExceptionAsync(response);
            response.Dispose();
            throw exception;
        }

        return response;
    }

    private static async Task<ApiException> CreateExceptionAsync(HttpResponseMessage response)
    {
        int statusCode = (int)response.StatusCode;
        ApiProblemDetails? problem = null;

        try
        {
            problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(JsonOptions);
        }
        catch (JsonException)
        {
            // The body was not valid JSON, the default message below is used
        }

        string message = problem?.Detail ?? problem?.Title ?? GetDefaultMessage(statusCode);
        return new ApiException(statusCode, message, problem);
    }

    private static string GetDefaultMessage(int statusCode)
    {
        if (statusCode == 401)
        {
            return "Please log in again.";
        }

        if (statusCode == 403)
        {
            return "You are not allowed to do this.";
        }

        if (statusCode == 404)
        {
            return "Not found.";
        }

        if (statusCode == 409)
        {
            return "This conflicts with existing data.";
        }

        return "A server error occurred. Please try again later.";
    }
}