
using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MediCare.Web.Services
{
    public class DoctorsApiClient
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public DoctorsApiClient(IHttpClientFactory httpClientFactory)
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

        // Get all doctors (Admin)
        public async Task<List<DoctorDto>> GetAllDoctorsAsync(string accessToken)
        {
            var client = CreateAuthorizedClient(accessToken);

            var response = await client.GetAsync("api/v1/admin/doctors");

            response.EnsureSuccessStatusCode();

            var doctors =
                await response.Content.ReadFromJsonAsync<List<DoctorDto>>();

            return doctors ?? new List<DoctorDto>();
        }

        // Get all specializations
        public async Task<List<Specialization>> GetSpecializationsAsync()
        {
            var client = _httpClientFactory.CreateClient("MediCareAPI");

            var response = await client.GetAsync("api/v1/specializations");

            response.EnsureSuccessStatusCode();

            var specializations =
                await response.Content.ReadFromJsonAsync<List<Specialization>>();

            return specializations ?? new List<Specialization>();
        }

        // Register a new doctor
        public async Task RegisterDoctorAsync(RegisterDoctorDto dto)
        {
            var client = _httpClientFactory.CreateClient("MediCareAPI");

            var response = await client.PostAsJsonAsync(
                "api/v1/auth/register/doctor",
                dto);

            response.EnsureSuccessStatusCode();
        }

        // Approve doctor (Admin)
        public async Task ApproveDoctorAsync(int doctorId, string accessToken)
        {
            var client = CreateAuthorizedClient(accessToken);

            var response = await client.PostAsync(
                $"api/v1/doctors/{doctorId}/approve",
                null);

            response.EnsureSuccessStatusCode();
        }

        // Reject doctor (Admin)
        public async Task RejectDoctorAsync(int doctorId, string accessToken)
        {
            var client = CreateAuthorizedClient(accessToken);

            var response = await client.PostAsync(
                $"api/v1/doctors/{doctorId}/reject",
                null);

            response.EnsureSuccessStatusCode();
        }
    }
}
