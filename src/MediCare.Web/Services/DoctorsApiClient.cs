using MediCare.Services.Dtos;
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

        public async Task<List<DoctorDto>> GetAllDoctorsAsync(string accessToken)
        {
            var client = _httpClientFactory.CreateClient("MediCareAPI");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var doctors = await client.GetFromJsonAsync<List<DoctorDto>>(
                "api/v1/admin/doctors");

            return doctors ?? new List<DoctorDto>();
        }
    }
}