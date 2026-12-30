using System.ComponentModel;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.AspNetCore;

/// <summary>
///     Authorizes the endpoint of an event host. The code LaunchPad's analyzer writes for the host calls it.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class EventHostAuthorization
{
    /// <summary>
    ///     Keeps the application's default policy on an endpoint that asks for it, whatever else is asked for. ASP.NET Core leaves the default
    ///     policy out where an endpoint or its group has an <see cref="AuthorizationPolicy" /> of its own, such as one written with
    ///     <c>RequireAuthorization(policy =&gt; ...)</c>, so asking for more would let in clients that aren't signed in.
    /// </summary>
    /// <param name="endpoint">The endpoint.</param>
    public static void KeepDefaultPolicy(IEndpointConventionBuilder endpoint)
    {
        ArgumentNullException.ThrowIfNull(endpoint);

        // After every convention of the endpoint and of the groups it is in.
        endpoint.Finally(
            static builder =>
            {
                if (!builder.Metadata.OfType<AuthorizationPolicy>().Any()) return;
                // An endpoint is built synchronously; ASP.NET Core's own provider has the policy at hand.
                var policy = builder.ApplicationServices.GetRequiredService<IAuthorizationPolicyProvider>().GetDefaultPolicyAsync().GetAwaiter().GetResult();
                builder.Metadata.Add(policy);
            }
        );
    }
}
