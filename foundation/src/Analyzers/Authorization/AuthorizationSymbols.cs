using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>An attribute, and the type it is written on.</summary>
internal readonly record struct Stated(AttributeData Attribute, INamedTypeSymbol On);

/// <summary>Finds the mediator's requests among the types of a compilation.</summary>
internal sealed class RequestTypes(ImmutableHashSet<ISymbol> requests)
{
    /// <summary>Null when the compilation doesn't reference the mediator.</summary>
    public static RequestTypes? Find(Compilation compilation)
    {
        var requests = KeryxMediator.Requests.SelectMany(kind => compilation.GetTypesByMetadataName(kind.MetadataName)).ToImmutableHashSet<ISymbol>(SymbolEqualityComparer.Default);
        return requests.IsEmpty ? null : new(requests);
    }

    /// <summary>Whether a class or struct is a request, or an abstract base of some.</summary>
    public bool Contains(ITypeSymbol type) =>
        type is { TypeKind: TypeKind.Class or TypeKind.Struct } && type.AllInterfaces.Any(i => requests.Contains(i.OriginalDefinition));

    /// <summary>A request declared in a class, at any depth, or null.</summary>
    public INamedTypeSymbol? Within(INamedTypeSymbol type) =>
        type.GetTypeMembers().Select(nested => Contains(nested) ? nested : Within(nested)).FirstOrDefault(nested => nested is { });

    /// <summary>The referenced assemblies that can declare a request or a behavior.</summary>
    public IEnumerable<IAssemblySymbol> Libraries(Compilation compilation)
    {
        var mediators = requests.Select(request => request.ContainingAssembly.Name).ToImmutableHashSet(StringComparer.Ordinal);
        return compilation.SourceModule.ReferencedAssemblySymbols.Where(assembly => mediators.Any(mediator => References(assembly, mediator)));
    }

    public static bool References(IAssemblySymbol assembly, string name) => assembly.Modules.Any(module => module.ReferencedAssemblies.Any(reference => reference.Name == name));
}

/// <summary>
///     What a request says about who may send it, read as <c>AccessRules</c> of <c>Rocket.Surgery.LaunchPad.Authorization</c> reads it when the
///     request is sent.
/// </summary>
internal static class AccessStatements
{
    public const string Package = "Rocket.Surgery.LaunchPad.Authorization";
    public const string Check = Package + ".AuthorizationCheck";
    /// <summary>The attribute that puts the rules of a request on an endpoint, in the package for ASP.NET Core.</summary>
    public const string RequireAccessOf = Package + ".AspNetCore.RequireAccessOfAttribute`1";
    /// <summary>What puts the rules of an event host on its endpoint, in the same package.</summary>
    public const string EventHostAccess = Package + ".AspNetCore.EventHostAccess";
    public const string RequireScope = Package + ".RequireScopeAttribute";
    public const string Unauthorized = "Rocket.Surgery.LaunchPad.Foundation.Unauthorized";
    public const string Forbidden = "Rocket.Surgery.LaunchPad.Foundation.Forbidden";
    public const string Rule = Package + ".AccessRuleAttribute";
    private const string Open = Package + ".AllowAnonymousRequestAttribute";
    private const string RequireAnyScope = Package + ".RequireAnyScopeAttribute";
    private const string RequirePolicy = Package + ".RequirePolicyAttribute";
    private const string RequireSignedIn = Package + ".RequireSignedInAttribute";
    private const string RunAsServiceIdentity = Package + ".RunAsServiceIdentityAttribute";
    private const string DeliveredRequest = "Rocket.Surgery.LaunchPad.Foundation.IDeliveredRequest";
    private const string CallerProvider = Package + ".ICallerProvider";
    private const string Notification = "Keryx.INotification";

    // What ASP.NET Core's authorization reads, by the interface and not by the attribute, as an application has its own. The others have no
    // such interface, and the check in the mediator doesn't see them either.
    private static readonly HashSet<string> ForeignInterfaces =
        [KnownNames.AuthorizeData, KnownNames.AuthorizationRequirementData, KnownNames.AllowAnonymous, KnownNames.RequiredScopeMetadata, KnownNames.RequiredScopeOrAppPermissionMetadata];
    private static readonly string[] ForeignAttributes = [KnownNames.GraphQLAuthorizeAttribute, "HotChocolate.Authorization.AllowAnonymousAttribute"];

    /// <summary>Whether an attribute is an access rule. One that isn't LaunchPad's own yet, such as an ability rule, is one too.</summary>
    public static bool IsRule(AttributeData attribute) => attribute.AttributeClass is { } type && type.InheritsFrom(Rule);

    public static bool IsOpen(AttributeData attribute) => attribute.AttributeClass.Is(Open);

    /// <summary>Whether an attribute names the service identity of a received event's handler. It is no rule.</summary>
    public static bool IsServiceIdentity(AttributeData attribute) => attribute.AttributeClass.Is(RunAsServiceIdentity);

    /// <summary>Whether an attribute says who may do something and isn't one of LaunchPad's.</summary>
    public static bool IsForeign(AttributeData attribute) =>
        attribute.AttributeClass is { } type
     && !IsRule(attribute)
     && !IsOpen(attribute)
     && ( type.AllInterfaces.Any(i => ForeignInterfaces.Contains(i.MetadataName())) || ForeignAttributes.Any(name => type.Is(name) || type.InheritsFrom(name)) );

    /// <summary>Whether only LaunchPad delivers a request, such as a received event. The check doesn't ask its rules.</summary>
    public static bool IsDelivered(INamedTypeSymbol type) => type.AllInterfaces.Any(i => i.Is(DeliveredRequest));

    /// <summary>Whether a type can be the application's own answer to who sends a request.</summary>
    public static bool SaysWhoTheCallerIs(INamedTypeSymbol type) => type is { TypeKind: TypeKind.Class, IsAbstract: false } && type.AllInterfaces.Any(i => i.Is(CallerProvider));

    public static bool IsNotification(INamedTypeSymbol type) => type.AllInterfaces.Any(i => i.Is(Notification));

    /// <summary>The rules of a request: its own and those of its base classes.</summary>
    public static ImmutableArray<Stated> Rules(INamedTypeSymbol request) =>
        [.. SelfAndBases(request).SelectMany(type => type.GetAttributes().Where(IsRule).Select(attribute => new Stated(attribute, type)))];

    /// <summary>A rule as the generators carry it.</summary>
    public static AccessRuleModel Model(AttributeData rule)
    {
        if (rule.AttributeClass.Is(RequireSignedIn)) return new(AccessRuleKind.SignedIn, EquatableArray<string>.Empty, true);
        if (rule.AttributeClass.Is(RequirePolicy))
        {
            var isNamed = rule.ConstructorArguments is [{ Kind: TypedConstantKind.Primitive, Value: string }];
            return new(AccessRuleKind.Policy, isNamed ? new[] { (string)rule.ConstructorArguments[0].Value! }.ToEquatableArray() : EquatableArray<string>.Empty, isNamed);
        }

        if (!rule.AttributeClass.Is(RequireScope) && !rule.AttributeClass.Is(RequireAnyScope)) return new(AccessRuleKind.Other, EquatableArray<string>.Empty, true);
        var isReadable = rule.ConstructorArguments is [{ Kind: TypedConstantKind.Array, IsNull: false } scopes] && scopes.Values.All(scope => scope.Kind != TypedConstantKind.Error);
        return new(rule.AttributeClass.Is(RequireScope) ? AccessRuleKind.AllScopes : AccessRuleKind.AnyScope, Scopes(rule).ToEquatableArray(), isReadable);
    }

    /// <summary>The request's own <c>[AllowAnonymousRequest]</c>, which isn't inherited.</summary>
    public static AttributeData? OpenOf(INamedTypeSymbol request) => request.GetAttributes().FirstOrDefault(IsOpen);

    public static IEnumerable<INamedTypeSymbol> SelfAndBases(INamedTypeSymbol type)
    {
        for (var current = type; current is { SpecialType: SpecialType.None }; current = current.BaseType) yield return current;
    }

    public static IEnumerable<INamedTypeSymbol> Around(INamedTypeSymbol type)
    {
        for (var current = type.ContainingType; current is { }; current = current.ContainingType) yield return current;
    }

    /// <summary>What is wrong with the names a rule was given, which its constructor throws for, or null.</summary>
    public static string? NameProblem(AttributeData rule) =>
        rule.AttributeClass.Is(RequirePolicy) ? PolicyProblem(rule)
        : IsServiceIdentity(rule) ? ServiceProblem(rule)
        : rule.AttributeClass.Is(RequireScope) || rule.AttributeClass.Is(RequireAnyScope) ? ScopesProblem(rule)
        : null;

    private static string? PolicyProblem(AttributeData rule) =>
        rule.ConstructorArguments is [{ Kind: not TypedConstantKind.Error, Value: var policy }] && string.IsNullOrWhiteSpace(policy as string)
            ? "names a blank policy, which ASP.NET Core would read as its default policy"
            : null;

    private static string? ServiceProblem(AttributeData rule) =>
        rule.ConstructorArguments is not [{ Kind: not TypedConstantKind.Error } name, { Kind: TypedConstantKind.Array } scopes] ? null
        : string.IsNullOrWhiteSpace(name.Value as string) ? "names a blank service"
        : scopes.IsNull ? "has null for its scopes"
        : ScopeProblem(scopes);

    private static string? ScopesProblem(AttributeData rule) =>
        rule.ConstructorArguments is not [{ Kind: TypedConstantKind.Array } scopes] ? null
        : scopes.IsNull || scopes.Values.IsEmpty ? "names no scope"
        : ScopeProblem(scopes);

    private static string? ScopeProblem(TypedConstant scopes)
    {
        foreach (var scope in scopes.Values)
        {
            if (scope.Kind == TypedConstantKind.Error) return null;
            var name = scope.Value as string;
            if (string.IsNullOrWhiteSpace(name)) return "names a blank scope";
            if (name!.Any(char.IsWhiteSpace)) return $"names the scope \"{name}\", which has white space in it; name each scope on its own";
        }

        return null;
    }

    /// <summary>The rules of a full request that a patch of it doesn't have.</summary>
    public static ImmutableArray<Stated> MissingFrom(ImmutableArray<Stated> patch, ImmutableArray<Stated> full)
    {
        var any = patch.Where(rule => rule.Attribute.AttributeClass.Is(RequireAnyScope)).Select(rule => Scopes(rule.Attribute)).ToArray();
        // Any one of a single scope is that scope.
        var every = patch.Where(rule => rule.Attribute.AttributeClass.Is(RequireScope))
                         .SelectMany(rule => Scopes(rule.Attribute))
                         .Concat(any.Where(some => some.Length == 1).Select(some => some[0]))
                         .ToImmutableHashSet(StringComparer.Ordinal);
        return [.. full.Where(rule => NameProblem(rule.Attribute) is null && !Has(rule.Attribute))];

        bool Has(AttributeData rule)
        {
            // The check refuses a caller who isn't signed in before it asks any rule.
            if (rule.AttributeClass.Is(RequireSignedIn)) return !patch.IsEmpty;
            var scopes = Scopes(rule);
            return rule.AttributeClass.Is(RequireScope) ? scopes.All(every.Contains)
                : rule.AttributeClass.Is(RequireAnyScope) ? scopes.Any(every.Contains) || any.Any(some => some.Length > 0 && some.All(scopes.Contains))
                : patch.Any(other => Text(other.Attribute) == Text(rule));
        }
    }

    /// <summary>A rule as it is written, with the name of its attribute as short as it goes.</summary>
    public static string ShortText(AttributeData rule) => HostReader.AttributeName(rule.AttributeClass!) + Arguments(rule);

    /// <summary>A rule as it can be written anywhere.</summary>
    public static string Text(AttributeData rule) => rule.AttributeClass!.FullyQualified() + Arguments(rule);

    private static string Arguments(AttributeData rule)
    {
        var parameters = rule.AttributeConstructor?.Parameters;
        string[] arguments =
        [
            .. rule.ConstructorArguments.SelectMany(
                (argument, index) => argument.Kind == TypedConstantKind.Array && !argument.IsNull && parameters?[index].IsParams is true ? argument.Values.Select(TypedConstantText) : [TypedConstantText(argument)]
            ),
            .. rule.NamedArguments.Select(argument => $"{argument.Key} = {TypedConstantText(argument.Value)}"),
        ];
        return arguments.Length == 0 ? "" : $"({string.Join(", ", arguments)})";
    }

    private static string TypedConstantText(TypedConstant constant) => Microsoft.CodeAnalysis.CSharp.TypedConstantExtensions.ToCSharpString(constant);

    private static string[] Scopes(AttributeData rule) =>
        rule.ConstructorArguments is [{ Kind: TypedConstantKind.Array, IsNull: false } scopes] ? [.. scopes.Values.Select(value => value.Value).OfType<string>()] : [];
}
