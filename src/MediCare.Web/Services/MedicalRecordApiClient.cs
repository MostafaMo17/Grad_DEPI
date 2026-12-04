using MediCare.Web.Models.Api;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MediCare.Web.Services;

// Thin client for the medical-record API. All ownership and role rules stay in the API.
public class MedicalRecordApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;

    public MedicalRecordApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<List<MedicalRecordApiDto>> GetMineAsync()
    {
        return GetAsync<List<MedicalRecordApiDto>>("medical-records/my-records");
    }

    public Task<MedicalRecordApiDto> GetByIdAsync(int medicalRecordId)
    {
        return GetAsync<MedicalRecordApiDto>("medical-records/" + medicalRecordId);
    }

    public Task<MedicalRecordApiDto?> GetByAppointmentIdAsync(int appointmentId)
    {
        return GetNullableAsync<MedicalRecordApiDto>(
            "medical-records/appointments/" + appointmentId);
    }

    public Task<List<MedicalRecordApiDto>> GetByPatientIdAsync(int patientId)
    {
        return GetAsync<List<MedicalRecordApiDto>>("medical-records/patients/" + patientId);
    }

    public Task<MedicalRecordApiDto> CreateForAppointmentAsync(
        int appointmentId,
        CreateMedicalRecordRequestDto dto)
    {
        return SendAsync<CreateMedicalRecordRequestDto, MedicalRecordApiDto>(
            HttpMethod.Post,
            "medical-records/appointments/" + appointmentId,
            dto);
    }

    public Task<MedicalRecordApiDto> UpdateAsync(
        int medicalRecordId,
        UpdateMedicalRecordRequestDto dto)
    {
        return SendAsync<UpdateMedicalRecordRequestDto, MedicalRecordApiDto>(
            HttpMethod.Put,
            "medical-records/" + medicalRecordId,
            dto);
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

    // Used when "not found" is a valid UI state (for example, an appointment with no record yet).
    private async Task<T?> GetNullableAsync<T>(string url) where T : class
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(url);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response);
        }

        return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
    }

    private async Task<TResponse> SendAsync<TRequest, TResponse>(
        HttpMethod method,
        string url,
        TRequest body)
    {
        using HttpRequestMessage request = new HttpRequestMessage(method, url);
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
            400 => "Please check the medical record details.",
            401 => "Please log in again.",
            403 => "You do not have permission to perform this action.",
            404 => "Medical record not found.",
            409 => "A medical record already exists for this appointment.",
            _ => "A server error occurred. Please try again later."
        };
    }
}
