using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace MediCare.Web.Services;

// HttpClient reports a dead API as HttpRequestException (or a timeout as TaskCanceledException).
// The rest of the web app already knows how to display ApiException, so convert both here.
public class ApiOutageHandler : DelegatingHandler
{
    private const string UnreachableMessage =
        "The clinic service is not reachable right now. Please try again in a moment.";

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(503, UnreachableMessage);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ApiException(503, "The clinic service did not respond in time. Please try again.");
        }
    }
}
