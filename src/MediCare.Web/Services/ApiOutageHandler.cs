using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace MediCare.Web.Services;

// HttpClient reports a dead API as HttpRequestException (or a timeout as TaskCanceledException).
// The rest of the web app already knows how to display ApiException, so convert both here.
public class ApiOutageHandler : DelegatingHandler
{
    private const string UnreachableMessage =
        "The clinic service is not reachable right now. Please try again in a moment.";

    private readonly ILogger<ApiOutageHandler> _logger;

    public ApiOutageHandler(ILogger<ApiOutageHandler> logger)
    {
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(
                ex,
                "API request failed. Method={Method} Url={Url} Error={Error} InnerError={InnerError}",
                request.Method,
                request.RequestUri,
                ex.Message,
                ex.InnerException?.Message);
            throw new ApiException(503, UnreachableMessage);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(
                ex,
                "API request timed out. Method={Method} Url={Url}",
                request.Method,
                request.RequestUri);
            throw new ApiException(503, "The clinic service did not respond in time. Please try again.");
        }
    }
}
