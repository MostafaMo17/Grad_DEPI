using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MediCare.Services.Interfaces;
using MimeKit;
using System.Net;

namespace MediCare.API.Services
{
    // Sends account emails through an SMTP server (Gmail by default) using MailKit
    // Settings come from User Secrets / environment variables
    public class SmtpEmailSender : IAccountEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendPasswordResetEmailAsync(string toEmail, string fullName, string resetToken)
        {
            string host = _configuration["Smtp:Host"] ?? "smtp.gmail.com";
            string portText = _configuration["Smtp:Port"] ?? "587";
            string username = _configuration["Smtp:Username"] ?? string.Empty;
            string password = _configuration["Smtp:Password"] ?? string.Empty;
            string senderName = _configuration["Smtp:SenderName"] ?? "MediCare";
            string webBaseUrl = _configuration["Web:BaseUrl"] ?? string.Empty;

            // Gmail only sends from the account that logged in, so the sender is the user name
            string senderEmail = _configuration["Smtp:SenderEmail"] ?? username;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning(
                    "Password reset email was NOT sent: SMTP is not configured. Set Smtp:Host, Smtp:Port, Smtp:Username, Smtp:Password and Smtp:SenderEmail with dotnet user-secrets or environment variables.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(webBaseUrl) || !int.TryParse(portText, out int port))
            {
                _logger.LogWarning(
                    "Password reset email was NOT sent: Web:BaseUrl or Smtp:Port is missing or not valid.");
                return false;
            }

            // The link is built here from a trusted server setting, never from a URL sent by the browser
            string resetLink = webBaseUrl.TrimEnd('/')
                + "/Account/ResetPassword?email=" + Uri.EscapeDataString(toEmail)
                + "&token=" + Uri.EscapeDataString(resetToken);

            string html = "<p>Hello " + WebUtility.HtmlEncode(fullName) + ",</p>"
                + "<p>We received a request to reset your MediCare password. "
                + "Click the link below to choose a new one. The link works for one hour.</p>"
                + "<p><a href=\"" + WebUtility.HtmlEncode(resetLink) + "\">Reset my password</a></p>"
                + "<p>If you did not ask for this, you can ignore this email. Your password will not change.</p>";

            string text = "Hello " + fullName + ",\n\n"
                + "We received a request to reset your MediCare password.\n"
                + "Open this link to choose a new one (valid for one hour):\n"
                + resetLink + "\n\n"
                + "If you did not ask for this, ignore this email.";

            try
            {
                MimeMessage message = new MimeMessage();
                message.From.Add(new MailboxAddress(senderName, senderEmail));
                message.To.Add(new MailboxAddress(fullName, toEmail));
                message.Subject = "Reset your MediCare password";

                BodyBuilder body = new BodyBuilder();
                body.HtmlBody = html;
                body.TextBody = text;
                message.Body = body.ToMessageBody();

                using SmtpClient client = new SmtpClient();
                client.Timeout = 15000;   // 15 seconds

                // Port 587 starts plain and upgrades to TLS (STARTTLS)
                await client.ConnectAsync(host, port, SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(username, password);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                return true;   // the SMTP server accepted it. This does not prove it reached the inbox
            }
            catch (AuthenticationException ex)
            {
                _logger.LogWarning(ex,
                    "Password reset email was NOT sent: the SMTP server rejected the user name or app password.");
                return false;
            }
            catch (Exception ex)
            {
                // A provider problem must never break the caller. The log has no token and no link
                _logger.LogWarning(ex, "Password reset email was NOT sent: the SMTP server failed.");
                return false;
            }
        }
    }
}