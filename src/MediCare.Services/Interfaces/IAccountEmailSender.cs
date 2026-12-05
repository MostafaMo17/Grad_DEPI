namespace MediCare.Services.Interfaces
{
    // lives in the API ,because it needs configuration and an HttpClient
    public interface IAccountEmailSender
    {
        // Returns true only when the provider accepted the message
        Task<bool> SendPasswordResetEmailAsync(string toEmail, string fullName, string resetToken);
    }
}