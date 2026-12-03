using MediCare.Web.Models.Api;

namespace MediCare.Web.Services;

// Small helpers to show appointments No business rules 
public static class AppointmentDisplay
{
    public static string StatusText(string status)
    {
        if (status == AppointmentStatuses.NoShow)
        {
            return "No-show";
        }

        return status;
    }

    public static string StatusClass(string status)
    {
        return "mc-status mc-status--" + status.ToLowerInvariant();
    }

    public static string ErrorText(ApiException ex)
    {
        if (ex.Errors != null)
        {
            foreach (string[] messages in ex.Errors.Values)
            {
                if (messages.Length > 0)
                {
                    return messages[0];
                }
            }
        }

        return ex.Message;
    }
}