using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Events;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;

/// <summary>The types the source generated JSON metadata of a compilation covers, unless the project turned the check off.</summary>
internal sealed record JsonCoverage(bool Required, EquatableArray<string> Types)
{
    public static JsonCoverage NotRequired { get; } = new(false, EquatableArray<string>.Empty);
}

/// <summary>
///     Warns when a project has a Minimal API operation whose body or response type no <c>JsonSerializerContext</c> declares.
/// </summary>
/// <remarks>
///     <para>
///         The generated request delegates read and write JSON with the <c>JsonTypeInfo</c> the application's HTTP JSON options resolve. Generators
///         can't see each other's output, so these generators can't declare a context for the System.Text.Json source generator to fill in: the
///         application declares one, and this check names the types it is missing. Without them the endpoint throws
///         <c>NotSupportedException</c> at run time: LaunchPad takes the reflection resolver out of the HTTP JSON options, JIT or native AOT
///         alike (ADR 0007).
///     </para>
///     <para>
///         The check runs for every project; <c>LaunchPadApiRequireJsonContext=false</c> turns it off. A type counts as declared when a context in the
///         compilation or a referenced assembly declares it, or one of the types it reaches through public properties, collections or base types.
///         The primitive types LaunchPad's own context declares (<c>SystemTextJsonJoint</c>) need no declaration.
///     </para>
/// </remarks>
internal static class JsonMetadataCoverage
{
    public const string RequireProperty = "build_property.LaunchPadApiRequireJsonContext";

    /// <summary>The diagnostic property that carries the missing type, fully qualified with <c>global::</c>.</summary>
    public const string TypeProperty = "type";

    /// <summary>A missing type as the diagnostic message and the code fix's title show it: <see cref="TypeProperty" /> without <c>global::</c>.</summary>
    public static string Display(string type) => type.Replace("global::", "");

    // What LaunchPad's own context (Rocket.Surgery.LaunchPad.Foundation.LaunchPadJsonSerializerContext) declares, as FullyQualified() writes it.
    private static readonly HashSet<string> LaunchPadTypes =
    [
        with(StringComparer.Ordinal),
        "object", "string", "bool", "byte", "short", "int", "long", "float", "double", "decimal", "char", "string[]", "object[]", "int[]",
        "global::System.Guid", "global::System.DateTime", "global::System.DateTimeOffset", "global::System.DateOnly", "global::System.TimeOnly",
        "global::System.TimeSpan", "global::System.Uri", "global::System.Text.Json.JsonElement", "global::System.Text.Json.JsonDocument",
        "global::System.Text.Json.Nodes.JsonNode", "global::System.Text.Json.Nodes.JsonObject", "global::System.Text.Json.Nodes.JsonArray",
    ];

    public static IncrementalValueProvider<JsonCoverage> Provider(IncrementalGeneratorInitializationContext context) =>
        context.AnalyzerConfigOptionsProvider
               .Select(static (options, _) => IsRequired(options.GlobalOptions))
               .Combine(context.CompilationProvider)
               .Select(static (pair, cancellationToken) => pair.Left ? new(true, Covered(pair.Right, cancellationToken)) : JsonCoverage.NotRequired)
               .WithTrackingName("JsonCoverage");

    /// <summary>The same for a project that has <paramref name="hosts" /> only, so no other project looks through its references for contexts.</summary>
    public static IncrementalValueProvider<JsonCoverage> Provider<T>(IncrementalGeneratorInitializationContext context, IncrementalValueProvider<EquatableArray<T>> hosts)
        where T : IEquatable<T> =>
        context.AnalyzerConfigOptionsProvider
               .Select(static (options, _) => IsRequired(options.GlobalOptions))
               .Combine(hosts.Select(static (hosts, _) => !hosts.IsEmpty))
               .Combine(context.CompilationProvider)
               .Select(static (pair, cancellationToken) => pair.Left is (true, true) ? new(true, Covered(pair.Right, cancellationToken)) : JsonCoverage.NotRequired)
               .WithTrackingName("EventJsonCoverage");

    /// <summary>Warns for each event a host sends that no context declares: publishing it would throw for want of a <c>JsonTypeInfo</c>.</summary>
    public static void Report(SourceProductionContext output, EquatableArray<EventHostReading> hosts, JsonCoverage coverage)
    {
        if (!coverage.Required) return;
        var covered = new HashSet<string>(coverage.Types, StringComparer.Ordinal);
        var reported = new HashSet<string>(StringComparer.Ordinal);
        foreach (var host in hosts)
        {
            foreach (var (listing, location) in host.Events)
            {
                if (!covered.Contains(listing.Type) && reported.Add(listing.Type)) output.ReportDiagnostic(Missing(listing.Type, location, host.Host.Name, listing.Name));
            }
        }
    }

    public static void Report(SourceProductionContext output, EquatableArray<HostReading> hosts, JsonCoverage coverage)
    {
        if (!coverage.Required) return;
        var covered = new HashSet<string>(coverage.Types, StringComparer.Ordinal);
        var reported = new HashSet<string>(StringComparer.Ordinal);
        foreach (var host in hosts)
        {
            if (!host.Host.HasMediator) continue;
            foreach (var (operation, location) in host.Operations)
            {
                foreach (var type in JsonTypes(operation))
                {
                    if (LaunchPadTypes.Contains(type) || covered.Contains(type) || !reported.Add(type)) continue;
                    output.ReportDiagnostic(Missing(type, location, host.Host.Name, operation.Name));
                }
            }
        }
    }

    // The code fix (AddJsonSerializableCodeFix) reads the type from the properties, not the message.
    private static Diagnostic Missing(string type, LocationInfo location, string host, string member) =>
        Diagnostic.Create(
            ApiDiagnostics.JsonMetadataMissing,
            location.ToLocation(),
            ImmutableDictionary<string, string?>.Empty.Add(TypeProperty, type),
            Display(type),
            host,
            member
        );

    // The body the request delegate reads and the response it writes: the item type of a stream, nothing for a void operation.
    private static IEnumerable<string> JsonTypes(OperationModel operation)
    {
        if (operation.HasBody) yield return operation.WireType;
        if (operation.ResponseTypeNotNull is not { } response) yield break;
        if (operation.Kind == RequestKind.Stream || ( operation.Kind != RequestKind.Void && !operation.ResponseIsUnit )) yield return response;
    }

    /// <summary>On unless the project sets <c>LaunchPadApiRequireJsonContext=false</c>.</summary>
    internal static bool IsRequired(AnalyzerConfigOptions options) =>
        !options.TryGetValue(RequireProperty, out var value) || !bool.TryParse(value, out var required) || required;

    // The types a context's [JsonSerializable] entries name.
    private static IEnumerable<ITypeSymbol> Declared(INamedTypeSymbol context, INamedTypeSymbol serializable) =>
        context.GetAttributes()
               .Where(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, serializable))
               .Select(a => a.ConstructorArguments is [{ Value: ITypeSymbol declared }, ..] ? declared : null)
               .OfType<ITypeSymbol>();

    /// <summary>Whether LaunchPad's own context declares a type, named as <c>FullyQualified()</c> writes it.</summary>
    internal static bool IsLaunchPadType(string type) => LaunchPadTypes.Contains(type);

    /// <summary>The types the contexts of a compilation and its references declare, and those they reach.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <param name="withManifests">
    ///     Count the types of the JSON context manifests too. An application's own context is written from them, so in an application they are
    ///     declared already, or the project turned that off; a library can't see that context.
    /// </param>
    internal static EquatableArray<string> Covered(Compilation compilation, CancellationToken cancellationToken, bool withManifests = false)
    {
        if (compilation.GetTypeByMetadataName("System.Text.Json.Serialization.JsonSerializerContext") is not { } context
         || compilation.GetTypeByMetadataName("System.Text.Json.Serialization.JsonSerializableAttribute") is not { } serializable)
        {
            return EquatableArray<string>.Empty;
        }

        var roots = new List<ITypeSymbol>();
        // A library of contracts has a manifest whether or not it uses System.Text.Json itself.
        if (withManifests) roots.AddRange(new[] { compilation.Assembly }.Concat(compilation.SourceModule.ReferencedAssemblySymbols).SelectMany(Listed));
        foreach (var assembly in new[] { compilation.Assembly }.Concat(compilation.SourceModule.ReferencedAssemblySymbols.Where(MayDeclareContexts)))
        {
            foreach (var type in Types(assembly.GlobalNamespace, cancellationToken))
            {
                if (DerivesFrom(type, context)) roots.AddRange(Declared(type, serializable));
            }
        }

        var covered = new HashSet<string>(StringComparer.Ordinal);
        var visited = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var pending = new Stack<ITypeSymbol>(roots);
        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var type = pending.Pop().WithNullableAnnotation(NullableAnnotation.NotAnnotated);
            if (!visited.Add(type)) continue;
            covered.Add(type.FullyQualified());
            foreach (var reached in Reached(type)) pending.Push(reached);
        }

        return covered.OrderBy(t => t, StringComparer.Ordinal).ToEquatableArray();
    }

    // The types of an assembly's JSON context manifest (JsonContextManifestGenerator).
    private static IEnumerable<ITypeSymbol> Listed(IAssemblySymbol assembly) =>
        assembly.GetAttributes()
                .Where(a => a.AttributeClass.Is("Rocket.Surgery.LaunchPad.Foundation.JsonContextTypeAttribute"))
                .Select(a => a.ConstructorArguments is [{ Value: ITypeSymbol listed }, ..] ? listed : null)
                .OfType<ITypeSymbol>();

    // The source generator writes metadata for every type a declared type reaches: element and type arguments, base types, the cases of a union,
    // the derived types an attribute names, the items of a collection, and the public properties and fields it serializes. Framework types are
    // leaves, apart from their type arguments.
    private static IEnumerable<ITypeSymbol> Reached(ITypeSymbol type)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                yield return array.ElementType;
                yield break;
            case INamedTypeSymbol named:
                foreach (var argument in named.TypeArguments) yield return argument;
                if (IsFramework(named)) yield break;
                if (named.BaseType is { SpecialType: SpecialType.None } baseType && !IsFramework(baseType)) yield return baseType;
                foreach (var attribute in named.GetAttributes())
                {
                    if (attribute.AttributeClass.Is("System.Text.Json.Serialization.JsonDerivedTypeAttribute") && attribute.ConstructorArguments is [{ Value: ITypeSymbol derived }, ..]) yield return derived;
                }

                foreach (var item in named.AllInterfaces.Where(i => i.MetadataName is "IEnumerable`1" or "IAsyncEnumerable`1" or "IDictionary`2" or "IReadOnlyDictionary`2").SelectMany(i => i.TypeArguments)) yield return item;
                if (named.GetAttributes().Any(a => a.AttributeClass.Is(UnionResults.UnionAttribute)) || named.AllInterfaces.Any(i => i.Is(UnionResults.UnionInterface)))
                {
                    foreach (var constructor in named.InstanceConstructors)
                    {
                        if (constructor is { DeclaredAccessibility: Accessibility.Public, Parameters: [var unionCase] }) yield return unionCase.Type;
                    }
                }

                if (DeserializationConstructor(named) is { } creates)
                {
                    foreach (var parameter in creates.Parameters) yield return parameter.Type;
                }

                // An interface has the members of the ones it extends too.
                foreach (var member in named.TypeKind == TypeKind.Interface ? named.GetMembers().Concat(named.AllInterfaces.Where(i => !IsFramework(i)).SelectMany(i => i.GetMembers())) : named.GetMembers())
                {
                    if (member.IsStatic || ( member.DeclaredAccessibility != Accessibility.Public && !HasAttribute(member, "System.Text.Json.Serialization.JsonIncludeAttribute") )) continue;
                    if (member is IPropertySymbol { IsIndexer: false } property) yield return property.Type;
                    else if (member is IFieldSymbol { IsImplicitlyDeclared: false } field) yield return field.Type;
                }

                yield break;
            default:
                break;
        }
    }

    // The constructor System.Text.Json creates a type with: the one that says so, or else, for a class, the only one there is.
    private static IMethodSymbol? DeserializationConstructor(INamedTypeSymbol type)
    {
        if (type.InstanceConstructors.FirstOrDefault(c => HasAttribute(c, "System.Text.Json.Serialization.JsonConstructorAttribute")) is { } marked) return marked;
        var constructors = type.InstanceConstructors.Where(c => c.DeclaredAccessibility == Accessibility.Public).ToArray();
        return !type.IsValueType && constructors is [var only] ? only : null;
    }

    private static bool HasAttribute(ISymbol symbol, string attribute) => symbol.GetAttributes().Any(a => a.AttributeClass.Is(attribute));

    // An application may use a namespace of Microsoft's, but its assemblies aren't signed as the framework's are.
    private static bool IsFramework(INamedTypeSymbol type) =>
        type is { ContainingAssembly.Identity.IsStrongName: true, DeclaringSyntaxReferences.IsEmpty: true } && type.ContainingNamespace?.ToDisplayString() is { } ns && ( ns == "System" || ns.StartsWith("System.", StringComparison.Ordinal) || ns.StartsWith("Microsoft.", StringComparison.Ordinal) );

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
    {
        for (var current = type.BaseType; current is { }; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType)) return true;
        }

        return false;
    }

    // Only assemblies that use System.Text.Json can declare a context; the framework's own contexts serialize the framework's types.
    private static bool MayDeclareContexts(IAssemblySymbol assembly) =>
        assembly.Name is not ( "netstandard" or "mscorlib" or "System.Text.Json" )
     && !assembly.Name.StartsWith("System.", StringComparison.Ordinal)
     && !( assembly.Identity.IsStrongName && assembly.Name.StartsWith("Microsoft.", StringComparison.Ordinal) )
     && assembly.Modules.Any(module => module.ReferencedAssemblies.Any(reference => reference.Name == "System.Text.Json"));

    private static IEnumerable<INamedTypeSymbol> Types(INamespaceSymbol ns, CancellationToken cancellationToken)
    {
        foreach (var type in ns.GetTypeMembers())
        {
            foreach (var nested in WithNested(type)) yield return nested;
        }

        foreach (var child in ns.GetNamespaceMembers())
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var type in Types(child, cancellationToken)) yield return type;
        }
    }

    private static IEnumerable<INamedTypeSymbol> WithNested(INamedTypeSymbol type)
    {
        yield return type;
        foreach (var nested in type.GetTypeMembers().SelectMany(WithNested)) yield return nested;
    }
}
