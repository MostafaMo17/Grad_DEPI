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
            // appsettings.Development.json ships these keys as empty strings, so a plain
            // "?? default" never applies. Treat blank values as missing and use the default.
            string host = GetSetting("Smtp:Host", "smtp.gmail.com");
            string portText = GetSetting("Smtp:Port", "587");
            string username = GetSetting("Smtp:Username", string.Empty);
            string password = GetSetting("Smtp:Password", string.Empty);
            string senderName = GetSetting("Smtp:SenderName", "MediCare");
            string webBaseUrl = GetSetting("Web:BaseUrl", string.Empty);

            // Gmail only sends from the account that logged in, so the sender is the user name
            string senderEmail = GetSetting("Smtp:SenderEmail", username);

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                // The API logs one clear warning at startup when SMTP is missing.
                return false;
            }

            if (string.IsNullOrWhiteSpace(webBaseUrl) || !int.TryParse(portText, out int port))
            {
                _logger.LogWarning(
                    "Password reset email was NOT sent: Web:BaseUrl or Smtp:Port is missing or not valid.");
                return false;
            }

            // Gmail displays app passwords in groups separated by spaces
            // ("abcd efgh ijkl mnop"). Those spaces are not part of the real password
            // and make SMTP authentication fail, so remove them for Google hosts.
            if (IsGoogleHost(host) && LooksLikeGroupedAppPassword(password))
            {
                password = string.Concat(password.Where(character => !char.IsWhiteSpace(character)));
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

                // Port 587 starts plain and upgrades to TLS (STARTTLS), port 465 is
                // TLS from the first byte. Both are common for Gmail.
                SecureSocketOptions socketOptions = port == 465
                    ? SecureSocketOptions.SslOnConnect
                    : SecureSocketOptions.StartTls;

                await client.ConnectAsync(host, port, socketOptions);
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

        // Empty strings are common in appsettings, so blank counts as "not configured".
        private string GetSetting(string key, string fallback)
        {
            string? value = _configuration[key];
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        private static bool IsGoogleHost(string host)
        {
            return string.Equals(host, "smtp.gmail.com", StringComparison.OrdinalIgnoreCase)
                || string.Equals(host, "smtp.googlemail.com", StringComparison.OrdinalIgnoreCase);
        }

        // Gmail app passwords are 16 letters shown as four groups of four. Only that
        // exact shape is normalized, so a normal password containing a space is kept.
        private static bool LooksLikeGroupedAppPassword(string password)
        {
            string compact = string.Concat(password.Where(character => !char.IsWhiteSpace(character)));
            return compact.Length == 16
                && compact.Length < password.Length
                && compact.All(char.IsLetter);
        }
    }
}