using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediCare.Web.Models.Api;

namespace MediCare.Web.Services;

// Talks to api/v1/admin/reports --> Bearer Token (AUtH)
public class ReportsApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;

    public ReportsApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<DashboardSummaryDto> GetSummaryAsync()
        => GetAsync<DashboardSummaryDto>("admin/reports/summary");

    public Task<List<ChartPointDto>> GetByStatusAsync()
        => GetAsync<List<ChartPointDto>>("admin/reports/appointments-by-status");

    public Task<List<ChartPointDto>> GetDailyAsync(int days)
        => GetAsync<List<ChartPointDto>>("admin/reports/appointments-daily?days=" + days);

    public Task<List<ChartPointDto>> GetDoctorsPerSpecializationAsync()
        => GetAsync<List<ChartPointDto>>("admin/reports/doctors-per-specialization");

    public Task<List<TopDoctorDto>> GetTopDoctorsAsync(int count)
        => GetAsync<List<TopDoctorDto>>("admin/reports/top-doctors?count=" + count);

    private async Task<T> GetAsync<T>(string url)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            int code = (int)response.StatusCode;
            string message = code switch
            {
                401 => "Please log in again.",
                403 => "This page is for admins only.",
                _ => "A server error occurred. Please try again later."
            };
            throw new ApiException(code, message);
        }

        T? result = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        if (result == null)
        {
            throw new ApiException(500, "The server returned an empty answer.");
        }
        return result;
    }
}