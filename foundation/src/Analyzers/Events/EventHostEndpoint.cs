using Rocket.Surgery.LaunchPad.Analyzers.Api.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using static Rocket.Surgery.LaunchPad.Analyzers.Api.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>What the generated endpoint of an event host has whatever its transport: its authorization.</summary>
internal static class EventHostEndpoint
{
    private const string Authorization = "global::Microsoft.AspNetCore.Builder.AuthorizationEndpointConventionBuilderExtensions";

    /// <summary>Every policy has to pass. A host that says nothing about who may connect is for authenticated users, rather than open.</summary>
    public static IEnumerable<CodeStatement> Authorize(EventHostModel host)
    {
        static CodeStatement Call(string method, params CodeExpression[] arguments) => Statement(Invoke(Member(Authorization, method), [Id("endpoint"), .. arguments]));
        // Without a policy or a role it is the application's default policy that says who may connect.
        static CodeStatement KeepDefaultPolicy() => Statement(Invoke(Member("global::Rocket.Surgery.LaunchPad.AspNetCore.EventHostAuthorization", "KeepDefaultPolicy"), Id("endpoint")));

        // The rules this generator sees leave the host without this method. One that another generator writes shows when the application runs.
        if (host is { HasAccessRules: true, HasEndpointAccess: false })
        {
            yield return If(
                Invoke(Member("global::System.Attribute", "IsDefined"), TypeOf(Type(host.FullyQualifiedName)), TypeOf(Type("global::" + AccessStatements.Rule))),
                Throw(
                    New(
                        Type("global::System.InvalidOperationException"),
                        [
                            Literal(
                                $"The event host {host.Name} has an access rule, and nothing asks it. Reference the package Rocket.Surgery.LaunchPad.Authorization.AspNetCore in the host's project."
                            ),
                        ]
                    )
                )
            );
        }

        if (host.AllowAnonymous)
        {
            yield return Call("AllowAnonymous");
            if (host.HasEndpointAccess) yield return RequireAccess();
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

        if (!host.Policies.Any() && !host.Roles.Any()) yield return KeepDefaultPolicy();
        if (host.HasEndpointAccess) yield return RequireAccess();

        // Added to all of the above: a rule never lets in a client whom the application's default policy keeps out. For a host without a rule as well,
        // as another generator may write one, which this one doesn't see and the running application does.
        CodeStatement RequireAccess() => Statement(Invoke(Member("global::" + AccessStatements.EventHostAccess, "RequireAccess"), Id("endpoint"), TypeOf(Type(host.FullyQualifiedName))));
    }
}
