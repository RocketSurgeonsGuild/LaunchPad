
using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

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

        if (!host.Policies.Any() && !host.Roles.Any()) yield return KeepDefaultPolicy();
    }
}
