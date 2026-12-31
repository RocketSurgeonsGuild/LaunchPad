using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>The authorization attributes an event host's transport does not read.</summary>
internal static class EventHostAuthorization
{
    /// <summary>The host's attributes that say who may connect, from where or how often, and that nothing reads (LPAD4011).</summary>
    public static IEnumerable<AttributeData> IgnoredAttributes(INamedTypeSymbol host)
    {
        var transport = EventNames.TransportOf(host);
        return host.GetAttributes().Where(attribute => !( EventNames.HasEndpoint(transport) && AccessStatements.IsRule(attribute) ) && Instead(attribute, transport) is { });
    }

    /// <summary>What to do instead of putting an unread attribute on an event host, or null when it is not ignored.</summary>
    public static string? Instead(AttributeData attribute, EventTransportKind transport) =>
        // [AllowAnonymousRequest] opens a request, and is no metadata of an endpoint.
        ( AccessStatements.IsOpen(attribute) ? IgnoredAttribute.Anonymous : HostAttributes.Ignored(attribute, HostKind.MinimalApi) ) switch
        {
            IgnoredAttribute.None => null,
            _ when transport is EventTransportKind.AzureServiceBus => "remove it, as a broker decides itself who may read from it",
            IgnoredAttribute.Cors => "call RequireCors(...) in ConfigureEndpoint instead",
            IgnoredAttribute.NoCors => "call WithMetadata(new DisableCorsAttribute()) in ConfigureEndpoint instead",
            IgnoredAttribute.RateLimiting => "call RequireRateLimiting(...) in ConfigureEndpoint instead",
            IgnoredAttribute.NoRateLimiting => "call DisableRateLimiting() in ConfigureEndpoint instead",
            IgnoredAttribute.Antiforgery => "remove it, as a client only receives events",
            IgnoredAttribute.Authorization => "say who may connect with Policy, Roles or AuthenticationSchemes in its [EventHost] instead",
            IgnoredAttribute.HostName => "call RequireHost(...) in ConfigureEndpoint instead",
            IgnoredAttribute.Anonymous => "remove it, or set AllowAnonymous = true in its [EventHost] to let everyone connect",
            _ => throw new ArgumentOutOfRangeException(nameof(attribute)),
        };
}
