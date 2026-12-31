using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;

using Alba;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

using Rocket.Surgery.LaunchPad.Authorization;

using Sample.Core;

namespace Sample.Testing;

/// <summary>
///     Who calls a sample application in a test. A client signs in the way its users do: with a token as <c>dotnet user-jwts</c> makes them, or
///     with the application's cookie where it has one.
/// </summary>
public static class Callers
{
    private const string Issuer = "dotnet-user-jwts";
    private static readonly byte[] Key = RandomNumberGenerator.GetBytes(32);
    private static readonly ServiceIdentity Tests = new("tests", [.. Scopes.All]);

    /// <summary>Opens a scope of a caller who may do everything, for what a test does through the mediator itself.</summary>
    public static AsyncServiceScope CreateCallerScope(this IServiceProvider services) => services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(Tests);

    /// <summary>A client whose user has <paramref name="scopes" />.</summary>
    public static HttpClient CreateClient(this IAlbaHost app, params IEnumerable<string> scopes) => new(app.CreateHandler(scopes)) { BaseAddress = app.Server.BaseAddress };

    /// <inheritdoc cref="CreateClient" />
    public static HttpMessageHandler CreateHandler(this IAlbaHost app, params IEnumerable<string> scopes) => app.Server.CreateHandler(scopes);

    /// <inheritdoc cref="CreateClient" />
    public static HttpMessageHandler CreateHandler(this TestServer server, params IEnumerable<string> scopes) =>
        new SignedIn(server.Services, string.Join(' ', scopes)) { InnerHandler = server.CreateHandler() };

    private static string Token(string scopes) =>
        new JsonWebTokenHandler().CreateToken(
            new SecurityTokenDescriptor
            {
                Issuer = Issuer,
                Audience = "launchpad-samples",
                Subject = new([new("sub", "alice"), new("scope", scopes)]),
                SigningCredentials = new(new SymmetricSecurityKey(Key), SecurityAlgorithms.HmacSha256),
            }
        );

    private sealed class SignedIn(IServiceProvider services, string scopes) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var cookies = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
            if (cookies.TicketDataFormat is { } format)
            {
                var user = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "alice"), new("scope", scopes)], CookieAuthenticationDefaults.AuthenticationScheme);
                var ticket = new AuthenticationTicket(new(user), new() { ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1) }, CookieAuthenticationDefaults.AuthenticationScheme);
                request.Headers.Add("Cookie", $"{cookies.Cookie.Name}={format.Protect(ticket)}");
            }
            else
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(scopes));
            }

            return base.SendAsync(request, cancellationToken);
        }
    }

    /// <summary>Has the application accept the tokens of <see cref="Callers" />, whose key is made anew for each run.</summary>
    public sealed class Extension : IAlbaExtension
    {
        public void Configure(IAlbaHostBuilder builder) =>
            builder.ConfigureServices(
                static services => services.PostConfigure<JwtBearerOptions>(
                    JwtBearerDefaults.AuthenticationScheme,
                    static options => options.TokenValidationParameters.IssuerSigningKeys = [new SymmetricSecurityKey(Key)]
                )
            );

        public Task Start(IAlbaHost host) => Task.CompletedTask;

        public void Dispose() { }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
