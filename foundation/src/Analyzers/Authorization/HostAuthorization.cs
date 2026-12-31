using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>
///     What an operation host and an event host have in common about who may call or connect: the settings that can't be read, and the attributes
///     nothing reads. Each is an error, and leaves what it is about out of the generated code.
/// </summary>
internal static class HostAuthorization
{
    /// <summary>The settings that ask something of the caller.</summary>
    public static readonly string[] Settings = ["Policy", "Roles", "AuthenticationSchemes"];

    /// <summary>
    ///     The authorization settings of an <c>[Operation&lt;T&gt;]</c> or an <c>[EventHost]</c> that would ask for less than they say, and why.
    /// </summary>
    public static IEnumerable<(string Setting, string Problem)> UnreadableSettings(IEnumerable<KeyValuePair<string, TypedConstant>> arguments)
    {
        foreach (var argument in arguments)
        {
            if (argument.Key != "AllowAnonymous" && !Settings.Contains(argument.Key)) continue;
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

    /// <summary>The attributes of a type and of every class it derives from.</summary>
    public static IEnumerable<AttributeData> AttributesWithInherited(INamedTypeSymbol type)
    {
        for (var current = type; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes()) yield return attribute;
        }
    }
}
