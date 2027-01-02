using System.Net.Http.Headers;

using Microsoft.AspNetCore.Http.Features;

using Showcase.Dashboard.Identity;

namespace Showcase.Dashboard.Telemetry;

/// <summary>
///     The backend of the map that runs in the browser (Showcase.Dashboard.Client): <c>/bff/telemetry</c> hands on the control room's
///     stream of positions. The browser sends its sign-in cookie, and the dashboard asks the control room with the token it keeps for that
///     session, so the page has no token and the control room needs no CORS.
/// </summary>
internal static partial class TelemetryRelay
{
    public static IEndpointConventionBuilder MapTelemetryRelay(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/bff/telemetry", static context => RelayAsync(context));

    private static async Task RelayAsync(HttpContext context)
    {
        var cancellationToken = context.RequestAborted;
        // 401 and not the redirect to the sign-in that a page gets: the caller is a fetch, which can't follow one to another site.
        if (context.User.Identity?.IsAuthenticated != true
         || await context.RequestServices.GetRequiredService<UserTokens>().GetAsync(context.User, cancellationToken) is not { Length: > 0 } token)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/events/telemetry-stream");
        request.Headers.Accept.Add(new("text/event-stream"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var client = context.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient(TelemetryFeed.StreamClient);
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                // What the control room said of this user: 401 or 403 are the page's to show. Anything else is the dashboard's trouble.
                context.Response.StatusCode = (int)response.StatusCode is 401 or 403 ? (int)response.StatusCode : StatusCodes.Status502BadGateway;
                return;
            }

            context.Response.ContentType = "text/event-stream";
            context.Response.Headers.CacheControl = "no-store";
            // Each event goes out as it comes in.
            context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await stream.CopyToAsync(context.Response.Body, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The browser left.
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            LogFailed(context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(TelemetryRelay).FullName!), exception);
            // Before the first byte the page gets a status; after it the stream ends, and the page opens another.
            if (!context.Response.HasStarted) context.Response.StatusCode = StatusCodes.Status502BadGateway;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Handing on the control room's positions failed")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
