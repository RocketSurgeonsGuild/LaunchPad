using System.Globalization;
using System.Net.ServerSentEvents;
using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.ServerSentEvents.Tests;

/// <summary>An application with every event host, wired by its joints alone, whose clients say who they are in a header.</summary>
internal static class Application
{
    public const string Scheme = "Header";
    public const string LaunchControl = "launch-control";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    public static async Task<WebApplication> Start(Action<WebApplicationBuilder>? configure = null, Action<WebApplication>? map = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication(Scheme).AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(Scheme, null);
        // Authentication brings data protection, whose keys would be the developer's own.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddAuthorizationBuilder().AddPolicy(LaunchControl, policy => policy.RequireRole("director"));
        configure?.Invoke(builder);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapLaunchEvents();
        app.MapCrewEvents();
        app.MapPublicEvents();
        app.MapStaffEvents();
        app.MapOpenApi();
        map?.Invoke(app);
        await app.StartAsync(Cancellation);
        return app;
    }

    /// <summary>
    ///     Puts another user in the context, as a middleware that adds claims does. ASP.NET Core calls it after authorization, or between
    ///     authentication and authorization where the application says so.
    /// </summary>
    public static void ReplaceUser(WebApplication app, bool beforeAuthorization)
    {
        if (beforeAuthorization) app.UseAuthentication();
        app.Use(
            (context, next) =>
            {
                context.User = new(context.User.Identities.Select(identity => new ClaimsIdentity(identity, [new("tenant", "guild")])));
                return next(context);
            }
        );
        if (beforeAuthorization) app.UseAuthorization();
    }

    /// <summary>Asks to connect to an event host, as an anonymous client or as a user with a role.</summary>
    public static async Task<HttpResponseMessage> Request(this WebApplication app, string route, string? role = null, string? user = null, DateTimeOffset? expires = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(route, UriKind.Relative));
        if (role is { }) request.Headers.Add("X-Role", role);
        if (user is { }) request.Headers.Add("X-User", user);
        if (expires is { } time) request.Headers.Add("X-Expires", time.ToString("O"));
        return await app.GetTestClient().SendAsync(request, HttpCompletionOption.ResponseHeadersRead, Cancellation);
    }

    /// <summary>Connects to an event host.</summary>
    public static async Task<Connection> Connect(this WebApplication app, string route, string? role = null, string? user = null, DateTimeOffset? expires = null)
    {
        var response = await app.Request(route, role, user, expires);
        response.EnsureSuccessStatusCode();
        return new(response, await response.Content.ReadAsStreamAsync(Cancellation));
    }

    /// <summary>Publishes an event as an application does, from a scope.</summary>
    public static async Task Publish<TEvent>(this WebApplication app, TEvent @event)
        where TEvent : notnull
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(@event, cancellationToken: Cancellation);
    }

    private sealed class HeaderAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (Request.Headers["X-Role"] is not [{ } role]) return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([new(ClaimTypes.Name, "someone"), new(ClaimTypes.Role, role)], Scheme.Name);
            if (Request.Headers["X-User"] is [{ } user]) identity.AddClaim(new("sub", user));
            var properties = new AuthenticationProperties();
            // It lets in who has expired already, as a bearer handler does for a few minutes.
            if (Request.Headers["X-Expires"] is [{ } expires]) properties.ExpiresUtc = DateTimeOffset.Parse(expires, CultureInfo.InvariantCulture);
            return Task.FromResult(AuthenticateResult.Success(new(new(identity), properties, Scheme.Name)));
        }
    }
}

/// <summary>A client of an event host.</summary>
internal sealed class Connection(HttpResponseMessage response, Stream stream) : IDisposable
{
    private readonly IAsyncEnumerator<SseItem<string>> _events = SseParser.Create(stream).EnumerateAsync(TestContext.Current!.Execution.CancellationToken).GetAsyncEnumerator();

    public HttpResponseMessage Response => response;

    /// <summary>The next event the client gets, or null when the server ends the stream.</summary>
    public async Task<SseItem<string>?> Next() => await _events.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(30)) ? _events.Current : null;

    public void Dispose()
    {
        stream.Dispose();
        response.Dispose();
    }
}
