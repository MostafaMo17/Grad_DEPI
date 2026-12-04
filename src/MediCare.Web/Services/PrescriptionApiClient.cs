using MediCare.Web.Models.Api;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MediCare.Web.Services;

public class PrescriptionApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;

    public PrescriptionApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<PrescriptionApiDto> CreateVersionAsync(CreatePrescriptionRequestDto dto)
    {
        return PostAsync<CreatePrescriptionRequestDto, PrescriptionApiDto>("prescriptions", dto);
    }

    public Task<PrescriptionApiDto> GetByIdAsync(int id)
    {
        return GetAsync<PrescriptionApiDto>("prescriptions/" + id);
    }

    public Task<List<PrescriptionApiDto>> GetByMedicalRecordIdAsync(int medicalRecordId)
    {
        return GetAsync<List<PrescriptionApiDto>>("prescriptions/medical-record/" + medicalRecordId);
    }

    public Task<PrescriptionApiDto?> GetCurrentByMedicalRecordIdAsync(int medicalRecordId)
    {
        return GetNullableAsync<PrescriptionApiDto>("prescriptions/medical-record/" + medicalRecordId + "/current");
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

    private async Task<T?> GetNullableAsync<T>(string url) where T : class
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(url);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response);
        }

        return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
    }

    private async Task<TResponse> PostAsync<TRequest, TResponse>(string url, TRequest body)
    {
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Content = new StringContent(
            JsonSerializer.Serialize(body, JsonOptions),
            Encoding.UTF8,
            "application/json");

        using HttpResponseMessage response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response);
        }

        TResponse? result = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions);
        if (result == null)
        {
            throw new ApiException(500, "The server returned an empty answer.");
        }

        return result;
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
        }

        string message = problem?.Detail ?? problem?.Title ?? GetDefaultMessage(statusCode);
        return new ApiException(statusCode, message, problem);
    }

    private static string GetDefaultMessage(int statusCode)
    {
        return statusCode switch
        {
            401 => "Please log in again.",
            403 => "You do not have permission to perform this action.",
            404 => "Not found.",
            409 => "This conflicts with existing data.",
            _ => "A server error occurred. Please try again later."
        };
    }
}