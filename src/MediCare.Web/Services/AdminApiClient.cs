using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using MediCare.Web.Models.Api;

namespace MediCare.Web.Services;

// Talks to api/v1/admin. The login token is added by BearerTokenHandler.
public class AdminApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;

    public AdminApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<PagedResultDto<DoctorListItemDto>> GetDoctorsAsync(
        string? status, string? search, int page, int pageSize)
    {
        string url = "admin/doctors?status=" + Uri.EscapeDataString(status ?? "all")
            + "&search=" + Uri.EscapeDataString(search ?? string.Empty)
            + "&page=" + page
            + "&pageSize=" + pageSize;

        return GetAsync<PagedResultDto<DoctorListItemDto>>(url);
    }

    public Task ApproveDoctorAsync(int doctorId)
    {
        return PostAsync("admin/doctors/" + doctorId + "/approve", null);
    }

    public Task RejectDoctorAsync(int doctorId, string reason)
    {
        return PostAsync("admin/doctors/" + doctorId + "/reject", new { reason });
    }

    public Task<PagedResultDto<PatientListItemDto>> GetPatientsAsync(
        string? search, int page, int pageSize)
    {
        string url = "admin/patients?search=" + Uri.EscapeDataString(search ?? string.Empty)
            + "&page=" + page
            + "&pageSize=" + pageSize;

        return GetAsync<PagedResultDto<PatientListItemDto>>(url);
    }

    public Task<List<SpecializationListItemDto>> GetSpecializationsAsync()
    {
        return GetAsync<List<SpecializationListItemDto>>("admin/specializations");
    }

    public Task CreateSpecializationAsync(string name)
    {
        return PostAsync("admin/specializations", new { name });
    }

    private async Task<T> GetAsync<T>(string url)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response);
        }

        T? result = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        if (result == null)
        {
            throw new ApiException(500, "The server returned an empty answer.");
        }

        return result;
    }

    private async Task PostAsync(string url, object? body)
    {
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url);

        if (body != null)
        {
            request.Content = new StringContent(
                JsonSerializer.Serialize(body, body.GetType(), JsonOptions),
                Encoding.UTF8,
                "application/json");
        }

        using HttpResponseMessage response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response);
        }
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
            // The body was not valid JSON; the default message below is used.
        }

        string message = problem?.Detail ?? problem?.Title ?? GetDefaultMessage(statusCode);
        return new ApiException(statusCode, message, problem);
    }

    private static string GetDefaultMessage(int statusCode)
    {
        return statusCode switch
        {
            401 => "Please log in again.",
            403 => "This page is for admins only.",
            404 => "Not found.",
            409 => "This conflicts with existing data.",
            _ => "A server error occurred. Please try again later."
        };
    }
}