using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>Who may call an operation: what its endpoint asks, and the access rules of its request, which the mediator asks too.</summary>
/// <param name="Policies">The policies the caller has to pass, all of them.</param>
/// <param name="Roles">The roles of which the caller has to have one.</param>
/// <param name="AuthenticationSchemes">What authenticates the caller in place of the application's default scheme.</param>
/// <param name="AllowAnonymous">Whether callers that aren't signed in are answered, whatever the application asks for otherwise.</param>
/// <param name="AccessRules">The rules on the request.</param>
internal sealed record OperationAuthorization(
    EquatableArray<string> Policies,
    EquatableArray<string> Roles,
    EquatableArray<string> AuthenticationSchemes,
    bool AllowAnonymous,
    EquatableArray<AccessRuleModel> AccessRules
);

/// <summary>
///     Reads who may call a host and its operations. What a transport can't enforce, or what can't be read, is an error and leaves the operation or
///     the host out of the server, as an error alone can be turned off: nothing is ever served that asks for less than was written.
/// </summary>
internal static class AuthorizationReader
{
    /// <summary>Whether the transport reads the attributes on the host's class (or a class it derives from) that say who may call it, from where or how often.</summary>
    public static bool CanRead(HostContext host)
    {
        var canAuthorize = true;
        foreach (var (attribute, arguments) in HostAuthorization.IgnoredAttributes(host.Host, host.Kind, host.Entries))
        {
            host.Report(ApiDiagnostics.HostAuthorizationIgnored, LocationInfo.From(attribute), arguments);
            canAuthorize = false;
        }

        return canAuthorize;
    }

    /// <summary>
    ///     All the authorization settings of an operation, or null, with a diagnostic, where the host can't enforce one of them, they contradict
    ///     each other or one can't be read. A new setting is read here and nowhere else.
    /// </summary>
    public static OperationAuthorization? Read(OperationContext operation)
    {
        var (args, host, name) = (operation.Settings, operation.Host.Host, operation.Name);
        var rules = AccessStatements.Rules(operation.Request);
        var unreadable = HostAuthorization.UnreadableSettings(args).ToArray();
        foreach (var (setting, problem) in unreadable) operation.Report(ApiDiagnostics.SettingNotReadable, name, setting, host.Name, problem);
        if (unreadable.Length > 0) return null;

        var set = HostAuthorization.Settings.Where(args.ContainsKey).ToArray();
        var anonymous = args.Flag("AllowAnonymous") is true ? "together with AllowAnonymous" : AnonymousHost(host, operation.Host.Kind);
        var contradicts = anonymous is { } && set.Length > 0;
        if (contradicts) operation.Report(ApiDiagnostics.AllowAnonymousWithAuthorization, name, string.Join(" and ", set), host.Name, anonymous!);
        // The mediator would still refuse, but the endpoint wouldn't, and the application doesn't start with both on one.
        var opensGuarded = anonymous is { } && !rules.IsEmpty;
        if (opensGuarded)
        {
            var opens = args.Flag("AllowAnonymous") is true ? $"sets AllowAnonymous on {host.Name}" : $"is on {host.Name}, {anonymous}";
            operation.Report(ApiDiagnostics.AllowAnonymousWithAccessRule, name, opens, AccessStatements.ShortText(rules[0].Attribute));
        }

        // HotChocolate authorizes a field against the user its request was authenticated as; it has no scheme of its own.
        var unenforceable = operation.Host.Kind is HostKind.GraphQLMutation or HostKind.GraphQLQuery && set.Contains("AuthenticationSchemes");
        if (unenforceable) operation.Report(ApiDiagnostics.AuthorizationNotEnforceable, name, "AuthenticationSchemes", host.Name, operation.Host.Kind.Describe());
        return contradicts || opensGuarded || unenforceable
            ? null
            : new(
                ( args.Texts("Policy") ?? [] ).ToEquatableArray(),
                ( args.Texts("Roles") ?? [] ).ToEquatableArray(),
                ( args.Texts("AuthenticationSchemes") ?? [] ).ToEquatableArray(),
                args.Flag("AllowAnonymous") ?? false,
                rules.Select(rule => AccessStatements.Model(rule.Attribute)).ToEquatableArray()
            );
    }

    // ASP.NET Core puts the attributes of a controller's or a gRPC service's class, inherited ones included, on its endpoints, where one that
    // allows anonymous callers wins over every authorization the operation asks for.
    private static string? AnonymousHost(INamedTypeSymbol host, HostKind kind) =>
        kind is HostKind.Controller or HostKind.GrpcService or HostKind.GrpcProtoService
     && HostAuthorization.AttributesWithInherited(host).FirstOrDefault(a => a.AttributeClass?.AllInterfaces.Any(i => i.Is(KnownNames.AllowAnonymous)) is true) is { AttributeClass: { } attribute }
            ? $"whose class has or inherits [{AttributeSettings.NameOf(attribute)}]"
            : null;
}
