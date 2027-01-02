using System.Security.Claims;
using System.Text.Json;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Authorization;

namespace Showcase.ServiceDefaults;

/// <summary>Whose tokens a service accepts, and what their roles stand for.</summary>
public static class ShowcaseAuthentication
{
    /// <summary>The claim the roles of a user end up in, whatever the issuer calls it.</summary>
    public const string RoleClaim = "role";

    /// <summary>
    ///     Accepts the access tokens of the identity provider the AppHost runs, Zitadel. Where it is and which audience a token needs is in the
    ///     configuration (Authentication:Schemes:Bearer), which the AppHost sets.
    /// </summary>
    /// <param name="builder">The application.</param>
    /// <param name="roles">
    ///     What each role may do in this service: the scopes its requests ask for with <c>[RequireScope]</c>. Zitadel knows the roles of a user
    ///     and nothing of these scopes, so LaunchPad is told what a role stands for (<see cref="AccessRuleOptions.RoleScopes" />).
    /// </param>
    public static IHostApplicationBuilder AddShowcaseAuthentication(this IHostApplicationBuilder builder, Action<RoleScopes> roles)
    {
        builder.Services
               .AddAuthentication()
               .AddJwtBearer(
                    options =>
                    {
                        // The claims keep the names they have in the token.
                        options.MapInboundClaims = false;
                        options.TokenValidationParameters.RoleClaimType = RoleClaim;
                        options.TokenValidationParameters.NameClaimType = "preferred_username";
                        options.Events = new()
                        {
                            OnTokenValidated = static context =>
                            {
                                if (context.Principal?.Identity is ClaimsIdentity identity) ReadRoles(identity);
                                return Task.CompletedTask;
                            },
                        };
                    }
                );
        builder.Services.AddAuthorization();
        builder.Services.Configure<AccessRuleOptions>(options => roles(options.RoleScopes));
        return builder;
    }

    /// <summary>
    ///     Makes a role claim of each role Zitadel put in the token. It sends them as one JSON object,
    ///     <c>"urn:zitadel:iam:org:project:roles": { "observer": { "org id": "org domain" } }</c>, which nothing else reads.
    /// </summary>
    public static void ReadRoles(ClaimsIdentity identity)
    {
        var roles = new HashSet<string>(StringComparer.Ordinal);
        foreach (var claim in identity.Claims.Where(static claim => claim.Type.StartsWith("urn:zitadel:iam:org:project:", StringComparison.Ordinal) && claim.Type.EndsWith("roles", StringComparison.Ordinal)))
        {
            try
            {
                using var document = JsonDocument.Parse(claim.Value);
                if (document.RootElement.ValueKind != JsonValueKind.Object) continue;
                foreach (var role in document.RootElement.EnumerateObject()) roles.Add(role.Name);
            }
            catch (JsonException)
            {
                // Not the object it should be: the caller has no role from it.
            }
        }

        foreach (var role in roles.Where(role => !identity.HasClaim(RoleClaim, role))) identity.AddClaim(new(RoleClaim, role));

        // The scopes of a token from Zitadel are what its client asked of OpenID Connect (openid, profile), never what the user may do: the
        // roles say that. LaunchPad counts roles only for a caller without a scope claim, so that claim goes.
        foreach (var scope in identity.FindAll("scope").ToList()) identity.TryRemoveClaim(scope);
    }
}
