
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediCare.Web.Models.Api;
using ServiceDtos = MediCare.Services.Dtos;

namespace MediCare.Web.Services;

// Handles appointment, availability and doctor vacation API requests.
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

    // Availability

    public Task<AvailabilityDto> GetAvailabilityAsync(
        int doctorId,
        DateOnly from,
        DateOnly to)
    {
        string url = "doctors/" + doctorId +
                     "/availability?from=" + FormatDate(from) +
                     "&to=" + FormatDate(to);

        return SendAsync<AvailabilityDto>(HttpMethod.Get, url, null);
    }

    // Appointment booking

    public Task<AppointmentDto> BookAsync(
        int doctorId,
        DateTime startUtc,
        string? reason,
        string? notes)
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

    // Main appointments list

    public Task<PagedResultDto<AppointmentDto>> GetMyAppointmentsAsync(
        string? status,
        DateOnly? from,
        DateOnly? to,
        bool ascending,
        int page,
        int pageSize)
    {
        List<string> parts = new();

        if (!string.IsNullOrWhiteSpace(status))
            parts.Add("status=" + Uri.EscapeDataString(status));

        if (from.HasValue)
            parts.Add("from=" + FormatDate(from.Value));

        if (to.HasValue)
            parts.Add("to=" + FormatDate(to.Value));

        parts.Add("ascending=" + ascending.ToString().ToLowerInvariant());
        parts.Add("page=" + page);
        parts.Add("pageSize=" + pageSize);

        string url = "appointments/me?" + string.Join("&", parts);

        return SendAsync<PagedResultDto<AppointmentDto>>(
            HttpMethod.Get, url, null);
    }

    public Task<AppointmentDto> GetAppointmentAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(
            HttpMethod.Get, "appointments/" + appointmentId, null);
    }

    // Appointment actions

    public Task<AppointmentDto> CancelAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(
            HttpMethod.Post, "appointments/" + appointmentId + "/cancel", null);
    }

    public Task<AppointmentDto> RescheduleAsync(
        int appointmentId,
        DateTime newStartUtc)
    {
        object body = new
        {
            newStartDateTimeUtc = DateTime.SpecifyKind(
                newStartUtc, DateTimeKind.Utc)
        };

        return SendAsync<AppointmentDto>(
            HttpMethod.Post,
            "appointments/" + appointmentId + "/reschedule",
            body);
    }

    public Task<AppointmentDto> ConfirmAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(
            HttpMethod.Post, "appointments/" + appointmentId + "/confirm", null);
    }

    public Task<AppointmentDto> RejectAsync(int appointmentId, string reason)
    {
        object body = new { reason };

        return SendAsync<AppointmentDto>(
            HttpMethod.Post, "appointments/" + appointmentId + "/reject", body);
    }

    public Task<AppointmentDto> CompleteAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(
            HttpMethod.Post, "appointments/" + appointmentId + "/complete", null);
    }

    public Task<AppointmentDto> NoShowAsync(int appointmentId)
    {
        return SendAsync<AppointmentDto>(
            HttpMethod.Post, "appointments/" + appointmentId + "/no-show", null);
    }

    // Doctor vacations

    public Task<List<DoctorVacationDto>> GetVacationsAsync()
    {
        return SendAsync<List<DoctorVacationDto>>(
            HttpMethod.Get, "doctor/vacations", null);
    }

    public Task<DoctorVacationDto> CreateVacationAsync(
        DateOnly startDate,
        DateOnly endDate,
        string? reason)
    {
        object body = new { startDate, endDate, reason };

        return SendAsync<DoctorVacationDto>(
            HttpMethod.Post, "doctor/vacations", body);
    }

    public Task<DoctorVacationDto> UpdateVacationAsync(
        int vacationId,
        DateOnly startDate,
        DateOnly endDate,
        string? reason)
    {
        object body = new { startDate, endDate, reason };

        return SendAsync<DoctorVacationDto>(
            HttpMethod.Put,
            "doctor/vacations/" + vacationId,
            body);
    }

    public Task DeleteVacationAsync(int vacationId)
    {
        return SendAsync(
            HttpMethod.Delete, "doctor/vacations/" + vacationId, null);
    }

    // Methods from the doctor / medical records branch

    public async Task<ServiceDtos.PagedResultDto<ServiceDtos.AppointmentDto>>
        GetMyAppointmentsAsync(
            string accessToken,
            ServiceDtos.AppointmentQueryDto query)
    {
        string queryString =
            $"?Page={query.Page}" +
            $"&PageSize={query.PageSize}" +
            $"&Ascending={query.Ascending}";

        if (query.Status.HasValue)
            queryString += $"&Status={query.Status.Value}";

        if (query.From.HasValue)
            queryString += $"&From={query.From.Value:yyyy-MM-dd}";

        if (query.To.HasValue)
            queryString += $"&To={query.To.Value:yyyy-MM-dd}";

        return await SendAsync<
            ServiceDtos.PagedResultDto<ServiceDtos.AppointmentDto>>(
                HttpMethod.Get,
                $"api/v1/appointments/me{queryString}",
                null,
                accessToken);
    }

    public async Task<ServiceDtos.AppointmentDto> GetAppointmentAsync(
        int appointmentId,
        string accessToken)
    {
        return await SendAsync<ServiceDtos.AppointmentDto>(
            HttpMethod.Get,
            $"api/v1/appointments/{appointmentId}",
            null,
            accessToken);
    }

    // Helpers

    private static string FormatDate(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private async Task<T> SendAsync<T>(
        HttpMethod method,
        string url,
        object? body,
        string? accessToken = null)
    {
        using HttpResponseMessage response =
            await SendRawAsync(method, url, body, accessToken);

        T? result = await response.Content.ReadFromJsonAsync<T>(JsonOptions);

        if (result == null)
            throw new ApiException(500, "The server returned an empty answer.");

        return result;
    }

    private async Task SendAsync(
        HttpMethod method,
        string url,
        object? body,
        string? accessToken = null)
    {
        using HttpResponseMessage response =
            await SendRawAsync(method, url, body, accessToken);
    }

    private async Task<HttpResponseMessage> SendRawAsync(
        HttpMethod method,
        string url,
        object? body,
        string? accessToken = null)
    {
        using HttpRequestMessage request = new(method, url);

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);
        }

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

    private static async Task<ApiException> CreateExceptionAsync(
        HttpResponseMessage response)
    {
        int statusCode = (int)response.StatusCode;
        ApiProblemDetails? problem = null;

        try
        {
            problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(
                JsonOptions);
        }
        catch (JsonException)
        {
            // Use the default message if the response is not valid JSON.
        }

        string message =
            problem?.Detail ??
            problem?.Title ??
            GetDefaultMessage(statusCode);

        return new ApiException(statusCode, message, problem);
    }

    private static string GetDefaultMessage(int statusCode)
    {
        return statusCode switch
        {
            401 => "Please log in again.",
            403 => "You are not allowed to do this.",
            404 => "Not found.",
            409 => "This conflicts with existing data.",
            _ => "A server error occurred. Please try again later."
        };
    }
}
