using System.Net.ServerSentEvents;
using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Events.Authorization.Tests;

/// <summary>An application with the event hosts, whose clients say their scopes in a header.</summary>
internal static class Application
{
    public const string Scheme = "Header";

    public static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    public static async Task<WebApplication> Start(Action<WebApplicationBuilder>? configure = null, Action<WebApplication>? map = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production", ApplicationName = typeof(Application).Assembly.GetName().Name });
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication(Scheme).AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(Scheme, null);
        // Authentication brings data protection, whose keys would be the developer's own.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddAuthorization();
        builder.Services.AddJsonTypeInfoResolver(EventsJsonContext.Default);
        builder.Services.AddSingleton<Orders>().AddScoped<CurrentCaller>();
        // As the code of a host that receives them does.
        builder.Services.AddReceivedEvent<PaymentSettled, OnPaymentSettled.Message>().AddReceivedEvent<Launched, OnLaunched.Message>();
        configure?.Invoke(builder);
        var app = await builder.ConfigureDovetail(Cancellation);
        ( map ?? MapHosts )(app);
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

    public static void MapHosts(WebApplication app)
    {
        app.MapLaunchEvents();
        app.MapCrewEvents();
        app.MapPadUpdates();
        app.MapBadgeEvents();
    }

    /// <summary>Asks to connect to a host over server-sent events, as nobody or as a user with scopes.</summary>
    public static async Task<HttpResponseMessage> Request(this WebApplication app, string route, string? scopes, HttpMethod? method = null)
    {
        using var request = new HttpRequestMessage(method ?? HttpMethod.Get, new Uri(route, UriKind.Relative));
        if (scopes is { }) request.Headers.Add("X-Scopes", scopes);
        return await app.GetTestClient().SendAsync(request, HttpCompletionOption.ResponseHeadersRead, Cancellation);
    }

    /// <summary>The first event a client gets.</summary>
    public static async Task<string> First(this HttpResponseMessage response)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(Cancellation);
        await foreach (var item in SseParser.Create(stream).EnumerateAsync(Cancellation)) return item.Data;
        throw new InvalidOperationException("The server ended the stream.");
    }

    /// <summary>A SignalR client that isn't connected yet.</summary>
    public static HubConnection Client(this WebApplication app, string route, string? scopes, bool skipsNegotiation = false)
    {
        var server = app.GetTestServer();
        return new HubConnectionBuilder()
              .WithUrl(
                   new Uri(server.BaseAddress, route),
                   HttpTransportType.WebSockets,
                   options =>
                   {
                       options.SkipNegotiation = skipsNegotiation;
                       if (scopes is { }) options.Headers.Add("X-Scopes", scopes);
                       options.HttpMessageHandlerFactory = _ => server.CreateHandler();
                       options.WebSocketFactory = async (context, cancellationToken) =>
                       {
                           var client = server.CreateWebSocketClient();
                           if (scopes is { }) client.ConfigureRequest = request => request.Headers["X-Scopes"] = scopes;
                           return await client.ConnectAsync(context.Uri, cancellationToken);
                       };
                   }
               )
              .Build();
    }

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
            if (Request.Headers["X-Scopes"] is not [{ } scopes]) return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([new(ClaimTypes.Name, "someone"), new("scope", scopes)], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new(new(identity), Scheme.Name)));
        }
    }
}
