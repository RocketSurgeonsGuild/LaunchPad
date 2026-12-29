using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.AspNetCore.Tests;

/// <summary>An ASP.NET Core application wired by its joints alone, whose clients say who they are in a header.</summary>
internal static class Application
{
    public const string Scheme = "Header";

    /// <summary>Alice may launch, Bob is signed in, and Dana is the director without a scope.</summary>
    public const string Alice = "alice;scope=rockets:write rockets:read logs:read";
    public const string Bob = "bob";
    public const string Dana = "dana;director=yes;scope=rockets:write";

    /// <summary>The test's, which the code that runs in the application doesn't have.</summary>
    public static CancellationToken Cancellation => TestContext.Current?.Execution.CancellationToken ?? CancellationToken.None;

    public static async Task<WebApplication> Start(Action<WebApplication> map, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddAuthentication(Scheme).AddScheme<HeaderOptions, HeaderAuthenticationHandler>(Scheme, null);
        // Authentication brings data protection, whose keys would be the developer's own.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddAuthorizationBuilder().AddPolicy("Director", policy => policy.RequireClaim("director"));
        builder.Services.AddSingleton<IAuthorizationRefusal<Result>, ResultRefusal>();
        builder.Services.AddJsonTypeInfoResolver(RequestsJsonContext.Default);
        builder.Services.AddSingleton<Seen>();
        builder.Services.AddSingleton<LaunchPadNews>();
        builder.Services.AddSingleton<KeptSenders>();
        configure?.Invoke(builder);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.UseExceptionHandler();
        map(app);
        try
        {
            await app.StartAsync(Cancellation);
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }

        return app;
    }

    /// <summary>A client that sends every request as a user, or as nobody.</summary>
    public static HttpClient Client(this WebApplication app, string? user)
    {
        var client = app.GetTestClient();
        if (user is { }) client.DefaultRequestHeaders.Add("X-User", user);
        return client;
    }

    /// <summary>A connection to a hub, not yet started.</summary>
    public static HubConnection Hub(this WebApplication app, string route, string? user, Action<IHubConnectionBuilder>? configure = null)
    {
        var server = app.GetTestServer();
        var builder = new HubConnectionBuilder().WithUrl(
            new Uri(server.BaseAddress, route),
            HttpTransportType.WebSockets,
            options =>
            {
                if (user is { }) options.Headers.Add("X-User", user);
                options.HttpMessageHandlerFactory = _ => server.CreateHandler();
                options.WebSocketFactory = async (context, cancellationToken) =>
                {
                    var client = server.CreateWebSocketClient();
                    if (user is { }) client.ConfigureRequest = request => request.Headers["X-User"] = user;
                    return await client.ConnectAsync(context.Uri, cancellationToken);
                };
            }
        );
        configure?.Invoke(builder);
        return builder.Build();
    }

    /// <summary>The name in an answer, or the case that refused it.</summary>
    public static string Text(this Result result) =>
        result switch
        {
            Launch launch => launch.By,
            Unauthorized => nameof(Unauthorized),
            Forbidden => nameof(Forbidden),
            _ => throw new NotImplementedException(),
        };
}

/// <summary>What a scheme answers a refused caller with.</summary>
public sealed class HeaderOptions : AuthenticationSchemeOptions
{
    public string? Challenge { get; set; }
    public string? RedirectTo { get; set; }
    public string? Page { get; set; }
}

public sealed class HeaderAuthenticationHandler(IOptionsMonitor<HeaderOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<HeaderOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers["X-User"] is not [{ } user]) return Task.FromResult(AuthenticateResult.NoResult());
        var parts = user.Split(';');
        var identity = new ClaimsIdentity([new(ClaimTypes.Name, parts[0]), .. parts.Skip(1).Select(it => it.Split('=')).Select(it => new Claim(it[0], it[1]))], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new(new(identity), Scheme.Name)));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        if (Options.RedirectTo is { } login)
        {
            Response.Redirect(login);
            return;
        }

        Response.StatusCode = StatusCodes.Status401Unauthorized;
        if (Options.Challenge is { } challenge) Response.Headers.WWWAuthenticate = challenge;
        if (Options.Page is not { } page) return;
        Response.ContentType = "text/plain";
        await Response.WriteAsync(page);
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        if (Options.RedirectTo is { } login) Response.Redirect(login);
        else Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}

/// <summary>What the answers to requests were that nobody waits for, by where they were sent.</summary>
public sealed class Seen
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<string>> _answers = new();

    public void Answer(string where, string answer) => Of(where).TrySetResult(answer);
    public Task<string> Next(string where) => Of(where).Task.WaitAsync(TimeSpan.FromSeconds(30), Application.Cancellation);

    private TaskCompletionSource<string> Of(string where) => _answers.GetOrAdd(where, _ => new(TaskCreationOptions.RunContinuationsAsynchronously));
}

/// <summary>The senders of service scopes, for a test to use once the scope has ended.</summary>
public sealed class KeptSenders
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<IServiceProvider>> _kept = new();

    public void Keep(string name, IServiceProvider services) => Of(name).TrySetResult(services);
    public Task<IServiceProvider> Get(string name) => Of(name).Task.WaitAsync(TimeSpan.FromSeconds(30), Application.Cancellation);

    private TaskCompletionSource<IServiceProvider> Of(string name) => _kept.GetOrAdd(name, _ => new(TaskCreationOptions.RunContinuationsAsynchronously));
}

/// <summary>News that every open page listens to, in the call of whoever announces it.</summary>
public sealed class LaunchPadNews
{
    public event Func<Task>? Announced;

    public async Task Announce()
    {
        foreach (var listener in Announced?.GetInvocationList().Cast<Func<Task>>() ?? []) await listener();
    }
}
