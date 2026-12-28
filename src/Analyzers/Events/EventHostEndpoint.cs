using Rocket.Surgery.LaunchPad.Analyzers.Api.Code;
using static Rocket.Surgery.LaunchPad.Analyzers.Api.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>What the generated endpoint of an event host has whatever its transport: a description of its events, and its authorization.</summary>
internal static class EventHostEndpoint
{
    private const string Authorization = "global::Microsoft.AspNetCore.Builder.AuthorizationEndpointConventionBuilderExtensions";
    private const string Events = "global::" + EventNames.Namespace;

    /// <summary>The <c>EventHostMetadata</c> of a host.</summary>
    public static CodeExpression Metadata(EventHostModel host) =>
        New(
            Type($"{Events}.EventHostMetadata"),
            Literal(host.Name),
            NewArray(
                Type($"{Events}.EventListing"),
                host.Events.Select(
                    listing => New(
                        Type($"{Events}.EventListing"),
                        [],
                        [("EventType", TypeOf(Type(listing.Type))), ("Name", Literal(listing.Name)), ("DocumentName", Literal(listing.DocumentName))]
                    )
                )
            )
        );

    /// <summary>Every policy has to pass. A host that says nothing about who may connect is for authenticated users, rather than open.</summary>
    public static IEnumerable<CodeStatement> Authorize(EventHostModel host)
    {
        static CodeStatement Call(string method, params CodeExpression[] arguments) => Statement(Invoke(Member(Authorization, method), [Id("endpoint"), .. arguments]));

        if (host.AllowAnonymous)
        {
            yield return Call("AllowAnonymous");
            yield break;
        }

        foreach (var policy in host.Policies) yield return Call("RequireAuthorization", Literal(policy));
        if (host.Roles.Any() || host.AuthenticationSchemes.Any())
        {
            var settings = new List<(string, CodeExpression)>();
            if (host.Roles.Any()) settings.Add(("Roles", Literal(string.Join(",", host.Roles))));
            if (host.AuthenticationSchemes.Any()) settings.Add(("AuthenticationSchemes", Literal(string.Join(",", host.AuthenticationSchemes))));
            yield return Call("RequireAuthorization", New(Type("global::Microsoft.AspNetCore.Authorization.AuthorizeAttribute"), [], settings));
        }
        else if (!host.Policies.Any())
        {
            yield return Call("RequireAuthorization");
        }
    }
}
