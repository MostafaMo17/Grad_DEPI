using MediCare.Web.Models.Api;
using System;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MediCare.Web.Services;

public class PatientApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter(),
            new NumberToStringJsonConverter()
        }
    };

    private readonly HttpClient _httpClient;

    public PatientApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<PatientProfileApiDto> GetMyProfileAsync()
    {
        return GetAsync<PatientProfileApiDto>("patients/me");
    }

    public Task<PatientProfileApiDto> UpdateMyProfileAsync(UpdatePatientProfileRequestDto dto)
    {
        return PutAsync<UpdatePatientProfileRequestDto, PatientProfileApiDto>("patients/me", dto);
    }

    public Task<PatientProfileApiDto> GetByIdAsync(int patientId)
    {
        return GetAsync<PatientProfileApiDto>("patients/" + patientId);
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

    private async Task<TResponse> PutAsync<TRequest, TResponse>(string url, TRequest body)
    {
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Put, url);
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

    private sealed class NumberToStringJsonConverter : JsonConverter<string?>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.Null => null,
                JsonTokenType.String => reader.GetString(),
                JsonTokenType.Number => reader.TryGetInt64(out long l)
                    ? l.ToString(CultureInfo.InvariantCulture)
                    : reader.GetDouble().ToString(CultureInfo.InvariantCulture),
                JsonTokenType.True => "true",
                JsonTokenType.False => "false",
                _ => throw new JsonException($"Cannot convert token {reader.TokenType} to string.")
            };
        }

        public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                writer.WriteStringValue(value);
            }
        }
    }
}