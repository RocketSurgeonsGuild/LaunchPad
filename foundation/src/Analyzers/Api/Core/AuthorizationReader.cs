using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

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
        foreach (var (attribute, arguments) in IgnoredAttributes(host.Host, host.Kind, host.Entries))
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
        var unreadable = UnreadableAuthorization(args).ToArray();
        foreach (var (setting, problem) in unreadable) operation.Report(ApiDiagnostics.SettingNotReadable, name, setting, host.Name, problem);
        if (unreadable.Length > 0) return null;

        var set = AuthorizationSettings.Where(args.ContainsKey).ToArray();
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

    /// <summary>
    ///     The authorization settings of an <c>[Operation&lt;T&gt;]</c> or an <c>[EventHost]</c> that would ask for less than they say, and why.
    /// </summary>
    public static IEnumerable<(string Setting, string Problem)> UnreadableAuthorization(IEnumerable<KeyValuePair<string, TypedConstant>> arguments)
    {
        foreach (var argument in arguments)
        {
            if (argument.Key != "AllowAnonymous" && !AuthorizationSettings.Contains(argument.Key)) continue;
            if (Unreadable(argument.Key, argument.Value) is { } problem) yield return (argument.Key, problem);
        }
    }

    // Why a setting that is there would ask for less than it says, or null. A constant another source generator writes has no value here, though
    // the application compiles; ASP.NET Core takes a blank policy or scheme for its default one, and splits roles and schemes at a comma, which
    // HotChocolate doesn't.
    private static string? Unreadable(string setting, TypedConstant value)
    {
        return value switch
        {
            { Kind: TypedConstantKind.Error } => AttributeSettings.ValueNotReadable,
            _ when setting == "AllowAnonymous" => value.Value is bool ? null : AttributeSettings.ValueNotReadable,
            { Kind: not TypedConstantKind.Array } => AttributeSettings.ValueNotReadable,
            { IsNull: true } or { Values.IsEmpty: true } => "it is empty; say what the caller has to have, or leave the setting out",
            _ when value.Values.Any(v => v.Kind == TypedConstantKind.Error) => AttributeSettings.ValueNotReadable,
            _ when value.Values.Any(v => string.IsNullOrWhiteSpace(v.Value as string)) => "one of its names is null or blank, which asks for nothing",
            _ when setting != "Policy" && value.Values.Select(v => (string)v.Value!).FirstOrDefault(v => v.Contains(',')) is { } list => $"\"{list}\" has a comma, at which ASP.NET Core splits it; list each name on its own",
            _ => null,
        };
    }

    // ASP.NET Core puts the attributes of a controller's or a gRPC service's class, inherited ones included, on its endpoints, where one that
    // allows anonymous callers wins over every authorization the operation asks for.
    private static string? AnonymousHost(INamedTypeSymbol host, HostKind kind) =>
        kind is HostKind.Controller or HostKind.GrpcService or HostKind.GrpcProtoService
     && AttributesWithInherited(host).FirstOrDefault(a => a.AttributeClass?.AllInterfaces.Any(i => i.Is(KnownNames.AllowAnonymous)) is true) is { AttributeClass: { } attribute }
            ? $"whose class has or inherits [{AttributeSettings.NameOf(attribute)}]"
            : null;

    /// <summary>
    ///     The attributes of a host that say who may call it, from where or how often, and that its transport never reads, each with the
    ///     arguments of the message of <see cref="ApiDiagnostics.HostAuthorizationIgnored" />.
    /// </summary>
    public static IEnumerable<(AttributeData Attribute, string[] Arguments)> IgnoredAttributes(INamedTypeSymbol host, HostKind kind, AttributeData[] entries)
    {
        foreach (var attribute in AttributesWithInherited(host).Concat(HookAttributes(host, kind, entries)))
        {
            var ignored = HostAttributes.Ignored(attribute, kind);
            if (ignored is IgnoredAttribute.None) continue;
            yield return (attribute, [AttributeSettings.NameOf(attribute.AttributeClass!), host.Name, $"{host.Name} is a {kind.Describe()} host", Instead(ignored, host, kind)]);
        }

        if (kind is not ( HostKind.Controller or HostKind.GrpcService or HostKind.GrpcProtoService )) yield break;

        // MVC and gRPC read what the class inherits, which an attribute can say it isn't ([Host], [DisableCors]). One the class has itself is its
        // own, and its [EnableCors] takes the place of a [DisableCors] it wouldn't inherit.
        var seen = new HashSet<ISymbol?>(host.GetAttributes().Select(a => a.AttributeClass), SymbolEqualityComparer.Default);
        var enablesCors = EnablesCors(host);
        for (var type = host.BaseType; type is { SpecialType: not SpecialType.System_Object }; type = type.BaseType)
        {
            foreach (var attribute in type.GetAttributes())
            {
                // What the attribute would do if nothing read it, as nothing does here. One the transport never reads at all is reported above.
                if (HostAttributes.Ignored(attribute, HostKind.MinimalApi) is IgnoredAttribute.None or IgnoredAttribute.Anonymous
                 || HostAttributes.Ignored(attribute, kind) is not IgnoredAttribute.None
                 || HostAttributes.IsInherited(attribute.AttributeClass!)
                 || enablesCors && HostAttributes.Ignored(attribute, HostKind.MinimalApi) is IgnoredAttribute.NoCors
                 || !seen.Add(attribute.AttributeClass))
                {
                    continue;
                }

                yield return (attribute, [AttributeSettings.NameOf(attribute.AttributeClass!), type.Name, $"{host.Name} doesn't inherit it", $"put it on {host.Name} itself"]);
            }

            enablesCors |= EnablesCors(type);
        }
    }

    private static bool EnablesCors(INamedTypeSymbol type) => type.GetAttributes().Any(a => HostAttributes.Ignored(a, HostKind.MinimalApi) is IgnoredAttribute.Cors);

    // The Configure{Operation} hooks of a Minimal API host are methods only the generated code calls, so nothing reads their attributes. A handler
    // the application wrote in the same class is one it maps itself, and ASP.NET Core reads that one's.
    private static IEnumerable<AttributeData> HookAttributes(INamedTypeSymbol host, HostKind kind, AttributeData[] entries) =>
        kind is not HostKind.MinimalApi
            ? []
            : entries.Select(e => e.AttributeClass!.TypeArguments[0])
                     .Select(request => $"Configure{Naming.OperationName(request.Name, request.ContainingType?.Name)}")
                     .Distinct()
                     .SelectMany(name => host.GetMembers(name))
                     .SelectMany(hook => hook.GetAttributes());

    private static string Instead(IgnoredAttribute ignored, INamedTypeSymbol host, HostKind kind)
    {
        const string checkToken = "with IAntiforgery.IsRequestValidAsync(...)";
        var isGraphQL = kind is HostKind.GraphQLMutation or HostKind.GraphQLQuery;
        var map = isGraphQL ? "MapGraphQL()" : $"Map{host.Name}()";
        return ignored switch
        {
            IgnoredAttribute.HostName => $"call RequireHost(...) on what {map} returns",
            IgnoredAttribute.Cors => $"call RequireCors(...) on what {map} returns",
            IgnoredAttribute.NoCors => $"call WithMetadata(new DisableCorsAttribute()) on what {map} returns",
            IgnoredAttribute.RateLimiting => $"call RequireRateLimiting(...) on what {map} returns",
            IgnoredAttribute.NoRateLimiting => $"call DisableRateLimiting() on what {map} returns",
            IgnoredAttribute.Antiforgery when kind is HostKind.MinimalApi => $"check the token in an endpoint filter, {checkToken}: call AddEndpointFilter(...) on the group that {map} returns",
            IgnoredAttribute.Antiforgery when isGraphQL => $"check the token in a middleware that runs before {map}, {checkToken}",
            IgnoredAttribute.Antiforgery => "remove it, as another site can only make a browser call a gRPC service where CORS allows it",
            IgnoredAttribute.Anonymous => "remove it, or set AllowAnonymous = true on each operation that lets everyone in",
            IgnoredAttribute.Authorization when kind is HostKind.MinimalApi => $"authorize the group that Map{host.Name}() returns with RequireAuthorization(...), or each operation with Policy, Roles or AuthenticationSchemes",
            IgnoredAttribute.Authorization when isGraphQL => "authorize each operation with Policy or Roles, or use HotChocolate's own [Authorize], which applies to the whole Mutation type",
            IgnoredAttribute.Authorization => "use ASP.NET Core's [Authorize]",
            IgnoredAttribute.None => throw new ArgumentOutOfRangeException(nameof(ignored)),
            _ => throw new ArgumentOutOfRangeException(nameof(ignored)),
        };
    }

    private static IEnumerable<AttributeData> AttributesWithInherited(INamedTypeSymbol type)
    {
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes()) yield return attribute;
        }
    }

    private static readonly string[] AuthorizationSettings = ["Policy", "Roles", "AuthenticationSchemes"];
}
