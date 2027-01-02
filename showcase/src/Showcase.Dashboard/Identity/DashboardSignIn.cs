using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Server.Circuits;

using Showcase.ServiceDefaults;

namespace Showcase.Dashboard.Identity;

/// <summary>
///     How a person signs in: at the identity provider the AppHost runs (Zitadel), with OpenID Connect's authorization code flow. The dashboard
///     is the only one that sees the tokens. The browser gets a cookie.
/// </summary>
internal static class DashboardSignIn
{
    private const string IdTokenHint = "id_token_hint";

    public static WebApplicationBuilder AddDashboardSignIn(this WebApplicationBuilder builder)
    {
        // What the AppHost made in Zitadel for the dashboard (Identity:Authority, :ProjectId, :ClientId, :ClientSecret).
        var identity = builder.Configuration.GetSection("Identity");

        builder.Services.AddSingleton<SessionTokens>();
        builder.Services.AddSingleton<UserTokens>();
        builder.Services.AddSingleton<CircuitServicesAccessor>();
        builder.Services.AddScoped<CircuitHandler, CircuitServicesHandler>();
        builder.Services.AddTransient<UserTokenHandler>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddCascadingAuthenticationState();
        builder.Services.AddAuthorization();

        builder.Services
               .AddAuthentication(
                    static options =>
                    {
                        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
                    }
                )
               .AddCookie(
                    static options =>
                    {
                        options.Cookie.Name = "showcase-dashboard";
                        options.ExpireTimeSpan = SessionTokens.SessionLength;
                        options.SlidingExpiration = false;
                        options.Events.OnValidatePrincipal = static async context =>
                        {
                            // A cookie whose tokens are gone (signed out elsewhere, or the cache was emptied) is no sign-in any more.
                            var sessions = context.HttpContext.RequestServices.GetRequiredService<SessionTokens>();
                            if (context.Principal?.FindFirstValue(UserTokens.SessionClaim) is not { Length: > 0 } sessionId
                             || !await sessions.ExistsAsync(sessionId, context.HttpContext.RequestAborted))
                            {
                                context.RejectPrincipal();
                            }
                        };
                        options.Events.OnSigningOut = static async context =>
                        {
                            if (context.HttpContext.User.FindFirstValue(UserTokens.SessionClaim) is { Length: > 0 } sessionId)
                                await context.HttpContext.RequestServices.GetRequiredService<SessionTokens>().RemoveAsync(sessionId, context.HttpContext.RequestAborted);
                        };
                    }
                )
               .AddOpenIdConnect(
                    options =>
                    {
                        var authority = identity["Authority"];
                        var projectId = identity["ProjectId"];
                        options.Authority = authority;
                        options.ClientId = identity["ClientId"];
                        options.ClientSecret = identity["ClientSecret"];
                        // Zitadel has HTTPS when the developer certificate is trusted, and plain HTTP on a build server.
                        options.RequireHttpsMetadata = authority?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ?? true;
                        options.ResponseType = "code";
                        options.UsePkce = true;
                        // The tokens stay out of the cookie: SessionTokens has them.
                        options.SaveTokens = false;
                        options.MapInboundClaims = false;
                        options.TokenValidationParameters.NameClaimType = "preferred_username";
                        options.TokenValidationParameters.RoleClaimType = ShowcaseAuthentication.RoleClaim;

                        options.Scope.Clear();
                        options.Scope.Add("openid");
                        options.Scope.Add("profile");
                        options.Scope.Add("email");
                        // a refresh token, so a page that stays open keeps working after the access token's hour
                        options.Scope.Add("offline_access");
                        // The access token is for the showcase's project, which is the audience the three services ask for, and has the user's roles there.
                        options.Scope.Add($"urn:zitadel:iam:org:project:id:{projectId}:aud");
                        options.Scope.Add("urn:zitadel:iam:org:projects:roles");

                        options.Events.OnTokenValidated = static async context =>
                        {
                            if (context.Principal?.Identity is not ClaimsIdentity user || context.TokenEndpointResponse is not { AccessToken: { Length: > 0 } accessToken } tokens)
                            {
                                context.Fail("The identity provider gave no access token.");
                                return;
                            }

                            // The roles, as the services read them from the access token: the pages show only what the user may do.
                            ShowcaseAuthentication.ReadRoles(user);

                            var sessionId = Guid.NewGuid().ToString("N");
                            user.AddClaim(new(UserTokens.SessionClaim, sessionId));
                            var time = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
                            var expiresIn = int.TryParse(tokens.ExpiresIn, System.Globalization.CultureInfo.InvariantCulture, out var seconds) ? seconds : 300;
                            await context.HttpContext.RequestServices
                                         .GetRequiredService<SessionTokens>()
                                         .StoreAsync(
                                              sessionId,
                                              new(accessToken, tokens.RefreshToken, tokens.IdToken, time.GetUtcNow().AddSeconds(expiresIn)),
                                              context.HttpContext.RequestAborted
                                          );
                        };
                        options.Events.OnRedirectToIdentityProviderForSignOut = static context =>
                        {
                            // Zitadel ends its own session only for whoever shows the ID token it gave.
                            if (context.Properties.GetParameter<string>(IdTokenHint) is { Length: > 0 } idToken) context.ProtocolMessage.IdTokenHint = idToken;
                            return Task.CompletedTask;
                        };
                    }
                );
        return builder;
    }

    /// <summary>The two addresses the layout links to. Every page asks for a user, so nothing else starts a sign-in.</summary>
    public static IEndpointRouteBuilder MapDashboardSignIn(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/sign-in",
            static (string? returnUrl) => Results.Challenge(
                new() { RedirectUri = returnUrl is { Length: > 1 } && returnUrl[0] == '/' && returnUrl[1] is not ('/' or '\\') ? returnUrl : "/" },
                [OpenIdConnectDefaults.AuthenticationScheme]
            )
        ).AllowAnonymous();

        // A link and no form: a sign-out somebody else's page starts costs the user a sign-in and nothing more.
        endpoints.MapGet(
            "/sign-out",
            static async (HttpContext context, SessionTokens sessions) =>
            {
                var properties = new AuthenticationProperties { RedirectUri = "/signed-out" };
                if (context.User.FindFirstValue(UserTokens.SessionClaim) is { Length: > 0 } sessionId
                 && await sessions.GetIdTokenAsync(sessionId, context.RequestAborted) is { Length: > 0 } idToken)
                {
                    properties.SetParameter(IdTokenHint, idToken);
                }

                return Results.SignOut(properties, [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]);
            }
        ).AllowAnonymous();

        endpoints.MapGet(
            "/signed-out",
            static () => Results.Content(
                """<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><title>Signed out</title><link rel="stylesheet" href="/app.css"></head><body><main class="signed-out"><h1>You are signed out</h1><p><a href="/">Sign in again</a></p></main></body></html>""",
                "text/html"
            )
        ).AllowAnonymous();
        return endpoints;
    }
}
