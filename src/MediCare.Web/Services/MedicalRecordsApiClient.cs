
using MediCare.Services.Dtos;
using System.Net;
using System.Net.Http.Json;

namespace MediCare.Web.Services
{
    public class MedicalRecordsApiClient
    {
        private readonly HttpClient _httpClient;

        public MedicalRecordsApiClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<MedicalRecordDto?> GetByAppointmentIdAsync(
            int appointmentId)
        {
            using var response = await _httpClient.GetAsync(
                $"medical-records/appointments/{appointmentId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<MedicalRecordDto>();
        }

        public async Task<List<MedicalRecordDto>> GetMyRecordsAsync()
        {
            using var response = await _httpClient.GetAsync(
                "medical-records/my-records");

            response.EnsureSuccessStatusCode();

            var records =
                await response.Content.ReadFromJsonAsync<List<MedicalRecordDto>>();

            return records ?? new List<MedicalRecordDto>();
        }

        public async Task<MedicalRecordDto> CreateAsync(
            int appointmentId,
            CreateMedicalRecordDto dto)
        {
            using var response = await _httpClient.PostAsJsonAsync(
                $"medical-records/appointments/{appointmentId}",
                dto);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<MedicalRecordDto>()
                ?? throw new InvalidOperationException(
                    "Medical record response was empty.");
        }
    }
}
