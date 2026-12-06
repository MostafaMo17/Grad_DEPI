using System.Threading.Tasks;
using MediCare.Web.Models.Api;

namespace MediCare.Web.Services;

// The ONLY way MediCare.Web talks to the API. Every method throws ApiException when the API returns an error
public interface IMediCareApiClient
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);
    Task<LoginResponseDto> RegisterPatientAsync(RegisterPatientRequestDto request);
    Task<LoginResponseDto> RegisterDoctorAsync(RegisterDoctorRequestDto request);
    Task<UserDto> GetMeAsync();

    Task ForgotPasswordAsync(ForgotPasswordRequestDto request);
    Task ResetPasswordAsync(ResetPasswordRequestDto request);
    Task<List<DoctorApiDto>> GetApprovedDoctorsAsync();
    Task<DoctorApiDto> GetApprovedDoctorAsync(int doctorId);
    Task<List<SpecializationOptionDto>> GetSpecializationsAsync();

    Task<PagedResultDto<NotificationDto>> GetNotificationsAsync(bool unreadOnly, int page, int pageSize);
    Task<int> GetUnreadCountAsync();
    Task MarkNotificationAsReadAsync(int notificationId);
    Task MarkAllNotificationsAsReadAsync();
    Task<HubTokenDto> GetHubTokenAsync();

}
