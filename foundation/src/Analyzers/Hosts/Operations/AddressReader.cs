using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>Where an HTTP operation is served, inside its host.</summary>
/// <param name="Verb">The HTTP method.</param>
/// <param name="Creates">Whether the operation's name says that it creates something, which it answers with 201 Created.</param>
/// <param name="Route">The route after the host's own.</param>
/// <param name="Tokens">The names of the route's values.</param>
internal sealed record OperationAddress(HttpVerb Verb, bool Creates, string Route, string[] Tokens)
{
    public bool HasBody => Verb is HttpVerb.Post or HttpVerb.Put or HttpVerb.Patch;
}

/// <summary>
///     Reads where a host and its operations are served. A setting of the address that can't be read is an error and leaves the operation or the
///     host out of the server: it would be served at another address than the one that was written, which a rule in front of the application may
///     not cover.
/// </summary>
internal static class AddressReader
{
    /// <summary>Whether the settings that decide where a host's operations are served can be read; one that can't would be taken for one that isn't there.</summary>
    /// <param name="host">The host.</param>
    /// <param name="settings">The settings of <c>[OperationHost]</c> the transport takes the address from.</param>
    public static bool CanRead(HostContext host, string[] settings)
    {
        var unreadable = settings.Where(host.Settings.IsUnreadable).ToArray();
        foreach (var name in unreadable) host.Report(ApiDiagnostics.SettingNotReadable, LocationInfo.From(host.Attribute!), host.Host.Name, name, "its [OperationHost]", AttributeSettings.ValueNotReadable);
        return unreadable.Length == 0;
    }

    /// <summary>The same for an operation, whose own settings win over those of <c>[ApiOperation]</c> on its request.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="settings">The settings the transport takes the address from, each with that of <c>[ApiOperation]</c> that stands in for it.</param>
    public static bool CanRead(OperationContext operation, (string Setting, string? OnRequest)[] settings)
    {
        var (args, onRequest) = (operation.Settings, operation.OnRequest);
        var isReadable = true;
        foreach (var (setting, settingOnRequest) in settings)
        {
            var isOnOperation = args.IsUnreadable(setting);
            var isOnRequest = settingOnRequest is { } && onRequest.IsUnreadable(settingOnRequest) && ( settingOnRequest == "GraphQLName" || args.Text(setting) is null );
            if (!isOnOperation && !isOnRequest) continue;
            operation.Report(ApiDiagnostics.SettingNotReadable, operation.Name, isOnOperation ? setting : settingOnRequest!, isOnOperation ? operation.Host.Host.Name : "its request's [ApiOperation]", AttributeSettings.ValueNotReadable);
            isReadable = false;
        }

        return isReadable;
    }

    /// <summary>
    ///     The routes of a controller, as MVC finds them: those of the nearest class that has any. A Group or RoutePrefix on the host itself is nearer
    ///     than the route of a class it derives from.
    /// </summary>
    public static AttributeData[] DeclaredRoutes(HostContext host)
    {
        for (var type = host.Host; type is { SpecialType: not SpecialType.System_Object }; type = type.BaseType)
        {
            var routes = type.GetAttributes().Where(a => a.AttributeClass?.AllInterfaces.Any(i => i.Is("Microsoft.AspNetCore.Mvc.Routing.IRouteTemplateProvider")) is true).ToArray();
            if (routes.Length > 0) return routes;
            if (host.Settings.ContainsKey("Group") || host.Settings.ContainsKey("RoutePrefix")) return [];
        }

        return [];
    }

    /// <summary>Whether the templates of a controller's own routes can be read.</summary>
    public static bool CanReadRoutes(HostContext host, AttributeData[] routes)
    {
        var unreadableRoutes = routes.Where(route => Template(route) is null).ToArray();
        foreach (var route in unreadableRoutes)
        {
            var problem = route.AttributeClass.Is(RouteAttribute) ? AttributeSettings.ValueNotReadable : "the attribute's own code decides it, which can't be read when the server is generated; use [Route]";
            // One of a base class in another assembly has no location.
            var location = LocationInfo.From(route) ?? LocationInfo.From(host.Host);
            host.Report(ApiDiagnostics.SettingNotReadable, location, host.Host.Name, "the template", $"its [{AttributeSettings.NameOf(route.AttributeClass!)}]", problem);
        }

        return unreadableRoutes.Length == 0;
    }

    private const string RouteAttribute = "Microsoft.AspNetCore.Mvc.RouteAttribute";

    /// <summary>
    ///     The template of a <c>[Route]</c>, or null for one that can't be read: C# leaves out an argument it can't bind, and an attribute that derives
    ///     from <c>[Route]</c> has its template in its own code.
    /// </summary>
    public static string? Template(AttributeData route) => route.AttributeClass.Is(RouteAttribute) ? route.ConstructorArguments.FirstOrDefault().Value as string : null;

    /// <summary>The HTTP method of an operation: the one that was written, else what the operation's name says.</summary>
    public static HttpVerb Verb(OperationContext operation) =>
        Naming.TryParseVerb(operation.Settings.Text("Verb") ?? operation.OnRequest.Text("Verb"), out var verb) ? verb : Naming.InferVerb(operation.Name).Verb;

    /// <summary>Where an operation is served over HTTP: at the route that was written, else at the one that follows from its name and its request's members.</summary>
    public static OperationAddress Read(OperationContext operation, List<TypeMember> members)
    {
        var (_, creates, remainder) = Naming.InferVerb(operation.Name);
        var verb = Verb(operation);
        var hasId = members.Any(m => string.Equals(m.Name, "Id", StringComparison.OrdinalIgnoreCase));
        var route = operation.Settings.Text("Route") ?? operation.OnRequest.Text("Path") ?? Constrain(Naming.DefaultPath(remainder, operation.Host.Noun, verb, hasId), members);
        return new(verb, creates, route, [.. RouteText.Tokens(route)]);
    }

    /// <summary>The operations that share a verb and a route, by their index. Two of different versions are told apart by their version, in the path or the query string.</summary>
    public static IEnumerable<int[]> DuplicateRoutes(IReadOnlyList<(HttpVerb Verb, string Route, string? Version)> operations) =>
        Enumerable.Range(0, operations.Count)
                  .GroupBy(i => (operations[i].Verb, Route: NormalizeRoute(operations[i].Route), operations[i].Version), static (_, same) => same.ToArray())
                  .Where(static same => same.Length > 1);

    private static string NormalizeRoute(string route) => string.Join("/", route.Trim('/').Split('/').Select(s => s.StartsWith("{", StringComparison.Ordinal) ? "{}" : s.ToLowerInvariant()));

    // A default route's tokens get the constraint of their member's type ({id:guid}), as hand-written routes usually do; a strong ID
    // (or any type with a Value) counts as the type of its Value. Routes written by the user are left as they are.
    private static string Constrain(string route, List<TypeMember> members)
    {
        foreach (var token in RouteText.Tokens(route).ToArray())
        {
            var member = members.FirstOrDefault(m => string.Equals(m.Name, token, StringComparison.OrdinalIgnoreCase));
            if (member is null || RouteConstraint(member.Type) is not { } constraint) continue;
            route = route.Replace("{" + token + "}", "{" + token + ":" + constraint + "}");
        }

        return route;
    }

    private static string? RouteConstraint(ITypeSymbol type)
    {
        var underlying = BindingReader.Element(type);
        var value = underlying.GetMembers("Value").OfType<IPropertySymbol>().FirstOrDefault(p => p is { IsStatic: false, DeclaredAccessibility: Accessibility.Public });
        var constraint = BuiltInConstraint(underlying);
        return constraint ?? ( value is { } && underlying.SpecialType == SpecialType.None ? BuiltInConstraint(value.Type) : null );
    }

    // A table, not a switch over SpecialType: the repository's IDE0072 fixer would fill a partial switch with throwing arms.
    private static readonly Dictionary<SpecialType, string> Constraints = new()
    {
        [SpecialType.System_Int32] = "int",
        [SpecialType.System_Int64] = "long",
        [SpecialType.System_Boolean] = "bool",
        [SpecialType.System_Decimal] = "decimal",
        [SpecialType.System_Double] = "double",
        [SpecialType.System_Single] = "float",
        [SpecialType.System_DateTime] = "datetime",
    };

    private static string? BuiltInConstraint(ITypeSymbol type) =>
        Constraints.TryGetValue(type.SpecialType, out var constraint) ? constraint : type.ToDisplayString() == "System.Guid" ? "guid" : null;
}
