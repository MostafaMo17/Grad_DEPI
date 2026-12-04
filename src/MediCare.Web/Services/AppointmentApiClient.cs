
using MediCare.Services.Dtos;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MediCare.Web.Services
{
    public class AppointmentApiClient
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public AppointmentApiClient(IHttpClientFactory httpClientFactory)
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

        public async Task<PagedResultDto<AppointmentDto>> GetMyAppointmentsAsync(
            string accessToken,
            AppointmentQueryDto query)
        {
            var client = CreateAuthorizedClient(accessToken);

            var queryString =
                $"?Page={query.Page}" +
                $"&PageSize={query.PageSize}" +
                $"&Ascending={query.Ascending}";

            if (query.Status.HasValue)
                queryString += $"&Status={query.Status.Value}";

            if (query.From.HasValue)
                queryString += $"&From={query.From.Value:yyyy-MM-dd}";

            if (query.To.HasValue)
                queryString += $"&To={query.To.Value:yyyy-MM-dd}";

            var response = await client.GetAsync(
                $"api/v1/appointments/me{queryString}");

            response.EnsureSuccessStatusCode();

            var result =
                await response.Content.ReadFromJsonAsync<PagedResultDto<AppointmentDto>>();

            return result ?? new PagedResultDto<AppointmentDto>();
        }

        public async Task<AppointmentDto> GetAppointmentAsync(
            int appointmentId,
            string accessToken)
        {
            var client = CreateAuthorizedClient(accessToken);

            var response = await client.GetAsync(
                $"api/v1/appointments/{appointmentId}");

            response.EnsureSuccessStatusCode();

            var appointment =
                await response.Content.ReadFromJsonAsync<AppointmentDto>();

            return appointment
                ?? throw new InvalidOperationException(
                    "Appointment response was empty.");
        }
    }
}
