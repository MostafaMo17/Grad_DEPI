
using MediCare.Services.Dtos;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MediCare.Web.Services
{
    public class MedicalRecordsApiClient
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public MedicalRecordsApiClient(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private HttpClient CreateAuthorizedClient(string accessToken)
        {
            var client = _httpClientFactory.CreateClient("MediCareAPI");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            return client;
        }

        public async Task<MedicalRecordDto?> GetByAppointmentIdAsync(
            int appointmentId,
            string accessToken)
        {
            var client = CreateAuthorizedClient(accessToken);

            var response = await client.GetAsync(
                $"api/v1/medical-records/appointments/{appointmentId}");

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<MedicalRecordDto>();
        }

        public async Task<List<MedicalRecordDto>> GetMyRecordsAsync(
            string accessToken)
        {
            var client = CreateAuthorizedClient(accessToken);

            var response = await client.GetAsync(
                "api/v1/medical-records/my-records");

            response.EnsureSuccessStatusCode();

            var records =
                await response.Content.ReadFromJsonAsync<List<MedicalRecordDto>>();

            return records ?? new List<MedicalRecordDto>();
        }

        public async Task<MedicalRecordDto> CreateAsync(
            int appointmentId,
            CreateMedicalRecordDto dto,
            string accessToken)
        {
            var client = CreateAuthorizedClient(accessToken);

            var response = await client.PostAsJsonAsync(
                $"api/v1/medical-records/appointments/{appointmentId}",
                dto);

            response.EnsureSuccessStatusCode();

            var record =
                await response.Content.ReadFromJsonAsync<MedicalRecordDto>();

            return record ?? throw new InvalidOperationException(
                "Medical record response was empty.");
        }
    }
}
