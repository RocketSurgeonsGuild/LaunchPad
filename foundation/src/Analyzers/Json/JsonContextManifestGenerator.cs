using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Events;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Json;

/// <summary>
///     Writes the JSON context manifest of an assembly: an <c>[assembly: JsonContextType(typeof(X))]</c> for every type of it that crosses the
///     wire as JSON. An application's build reads the manifests of its referenced assemblies and generates the JSON context that declares them.
/// </summary>
/// <remarks>
///     <para>
///         Listed: every mediator request (a Keryx <c>IRequest&lt;T&gt;</c>, <c>IRequest</c> or <c>IStreamRequest&lt;T&gt;</c>) and its
///         response or stream item type (the cases of a union response, without LaunchPad's standard problems; a stream's
///         <c>IAsyncEnumerable&lt;T&gt;</c> too), every <c>IPropertyTracking&lt;T&gt;</c> type with its target, and every type marked
///         <c>[IncludeInJsonContext]</c>. So is every event: a type marked <c>[Event]</c>, and every type an event host lists with
///         <c>[Sends&lt;T&gt;]</c> or <c>[Receives&lt;T&gt;]</c>. An event that is a union is listed as the union, since it is written as one. A response that is a page (<c>CursorPage&lt;T&gt;</c>, <c>OffsetPage&lt;T&gt;</c>) lists its item type too. Only public types are listed, since the application's context names them.
///     </para>
///     <para>The request of a received event (<c>Received&lt;T&gt;</c>) and its outcome are not listed: only the event itself is read from JSON.</para>
///     <para>Nothing is written when the compilation doesn't reference Rocket.Surgery.LaunchPad.Foundation.</para>
/// </remarks>
[Generator]
public sealed class JsonContextManifestGenerator : IIncrementalGenerator
{
    private const string ManifestAttribute = "Rocket.Surgery.LaunchPad.Foundation.JsonContextTypeAttribute";
    private const string IncludeAttribute = "Rocket.Surgery.LaunchPad.Foundation.IncludeInJsonContextAttribute";
    private const string PropertyTracking = "Rocket.Surgery.LaunchPad.Foundation.IPropertyTracking`1";
    private const string UnionAttribute = "System.Runtime.CompilerServices.UnionAttribute";
    private const string UnionInterface = "System.Runtime.CompilerServices.IUnion";
    private const string Problem = "Rocket.Surgery.LaunchPad.Foundation.Problem";
    private const string ProblemDetailsData = "Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData";
    private static readonly HashSet<string> PageTypes = [with(StringComparer.Ordinal), "Rocket.Surgery.LaunchPad.Foundation.CursorPage`1", "Rocket.Surgery.LaunchPad.Foundation.OffsetPage`1"];

    private static readonly SymbolDisplayFormat FullyQualified = SymbolDisplayFormat.FullyQualifiedFormat;

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var types = context.SyntaxProvider
                           .CreateSyntaxProvider(
                                static (node, _) => node is TypeDeclarationSyntax declaration
                                 && ( declaration.BaseList is { } || declaration.AttributeLists.Count > 0 ),
                                static (ctx, ct) => Listed(ctx, ct)
                            )
                           .Where(static listed => listed.Length > 0)
                           .Collect()
                           .Select(
                                static (all, _) => string.Join(
                                    "\n",
                                    all.SelectMany(e => e.Split('\n')).Where(e => e.Length > 0).Distinct().OrderBy(e => e, StringComparer.Ordinal)
                                )
                            )
                           .WithTrackingName("JsonContextManifest");
        var hasManifest = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName(ManifestAttribute) is { });

        context.RegisterSourceOutput(
            types.Combine(hasManifest),
            static (output, pair) =>
            {
                var (names, manifest) = pair;
                if (!manifest || names.Length == 0) return;
                output.AddSource("Rocket.Surgery.LaunchPad.Foundation.JsonContextManifest.g.cs", Emit(names.Split('\n')));
            }
        );
    }

    // The types one declaration lists, as fully qualified names, one per line (a string, which compares by its value).
    private static string Listed(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol type) return "";
        // An event host is a static class, and what it lists may be another assembly's type.
        var events = EventNames.EventHost(type) is { } ? EventNames.Listings(type).Select(a => a.AttributeClass!.TypeArguments[0]).ToArray() : [];
        if (events.Length == 0 && ( type.IsGenericType || type.IsStatic || type.TypeKind is not ( TypeKind.Class or TypeKind.Struct or TypeKind.Enum or TypeKind.Interface ) )) return "";

        var compilation = context.SemanticModel.Compilation;
        var listed = new SortedSet<string>(StringComparer.Ordinal);
        void Add(ITypeSymbol candidate)
        {
            var unwrapped = Unwrap(candidate);
            if (IsListable(unwrapped)) listed.Add(unwrapped.ToDisplayString(FullyQualified));
            // A page of Foundation's (CursorPage<T>, OffsetPage<T>) lists its item type too, as a response of its own would be.
            if (unwrapped is INamedTypeSymbol { TypeArguments: [var item] } page && PageTypes.Contains(MetadataName(page.OriginalDefinition))) Add(item);
        }

        foreach (var listing in events) Add(listing);
        if (type.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() is IncludeAttribute or EventNames.EventAttribute)) Add(type);

        foreach (var implemented in type.AllInterfaces)
        {
            var name = MetadataName(implemented.OriginalDefinition);
            if (name == PropertyTracking)
            {
                Add(type);
                Add(implemented.TypeArguments[0]);
                continue;
            }

            if (RequestInterface(name) is not { } request || type.AllInterfaces.Any(i => i.ToDisplayString() == EventNames.ReceivedEvent)) continue;
            Add(type);
            if (request.Shape is MediatorRequestShape.Void || implemented.TypeArguments.Length <= request.ResponseTypeArgumentIndex) continue;
            var response = implemented.TypeArguments[request.ResponseTypeArgumentIndex];
            // A union response travels as its cases, never as the union: the transports write the value case, and an error case as its
            // transport's error shape. LaunchPad's standard problems need no listing; a custom error case's members do.
            if (UnionCases(response) is { } cases)
            {
                foreach (var unionCase in cases)
                {
                    if (!IsUnit(unionCase) && !IsProblem(unionCase)) Add(unionCase);
                }
            }
            else if (!IsUnit(response))
            {
                Add(response);
                // A stream is described as IAsyncEnumerable<T> (the OpenAPI document reads its metadata), and written item by item.
                if (request.Shape is MediatorRequestShape.Stream
                 && compilation.GetTypeByMetadataName("System.Collections.Generic.IAsyncEnumerable`1") is { } asyncEnumerable)
                {
                    Add(asyncEnumerable.Construct(Unwrap(response)));
                }
            }
        }

        return string.Join("\n", listed);
    }

    private static MediatorRequestInterface? RequestInterface(string name)
    {
        foreach (var request in KeryxMediator.Requests)
        {
            if (request.MetadataName == name) return request;
        }

        return null;
    }

    // The union contract the operation host generators read (foundation/src/Analyzers/Api/Core/UnionResults.cs): [Union] or IUnion by full name, with a
    // public one-parameter constructor per case. Null when the type isn't a union.
    private static IReadOnlyList<ITypeSymbol>? UnionCases(ITypeSymbol type)
    {
        if (Unwrap(type) is not INamedTypeSymbol named) return null;
        if (!named.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == UnionAttribute)
         && !named.AllInterfaces.Any(i => i.ToDisplayString() == UnionInterface))
        {
            return null;
        }

        // Not IsImplicitlyDeclared: the case constructors of a native `union` declaration are, while it is in source.
        var cases = named.InstanceConstructors
                         .Where(c => c is { DeclaredAccessibility: Accessibility.Public, Parameters.Length: 1, IsGenericMethod: false })
                         .Where(c => c.Parameters[0].RefKind is RefKind.None or RefKind.In)
                         .Select(c => c.Parameters[0].Type)
                         .ToArray();
        return cases.Length < 2 ? null : cases;
    }

    // LaunchPad's standard problems (not found, invalid, …) are written as problem details by every transport.
    private static bool IsProblem(ITypeSymbol type) =>
        Unwrap(type).ToDisplayString() == Problem || Unwrap(type).AllInterfaces.Any(i => i.ToDisplayString() == ProblemDetailsData);

    private static ITypeSymbol Unwrap(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var underlying] }
            ? underlying
            : type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);

    private static bool IsUnit(ITypeSymbol type) => MetadataName(type.OriginalDefinition) == KeryxMediator.UnitType;

    // The application's context names the type, so it must be public all the way down; primitives need no listing.
    private static bool IsListable(ITypeSymbol type) =>
        type switch
        {
            { SpecialType: not SpecialType.None } => false,
            ITypeParameterSymbol => false,
            IArrayTypeSymbol array => IsListable(array.ElementType) || IsPublic(array.ElementType),
            INamedTypeSymbol named => IsPublic(named) && named.TypeArguments.All(a => a is not ITypeParameterSymbol && ( a.SpecialType != SpecialType.None || IsPublic(a) )),
            _ => false,
        };

    private static bool IsPublic(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) return IsPublic(array.ElementType);
        for (ISymbol? current = type; current is INamedTypeSymbol; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public) return false;
        }

        return type is INamedTypeSymbol named ? named.TypeArguments.All(a => a.SpecialType != SpecialType.None || IsPublic(a)) : type.SpecialType != SpecialType.None;
    }

    private static string MetadataName(ITypeSymbol type) =>
        type.ContainingType is { } containing
            ? MetadataName(containing) + "+" + type.MetadataName
            : type.ContainingNamespace is { IsGlobalNamespace: false } ns
                ? ns.ToDisplayString() + "." + type.MetadataName
                : type.MetadataName;

    private static string Emit(IEnumerable<string> types)
    {
        var builder = new StringBuilder();
        builder.AppendLine("// <auto-generated/>");
        builder.AppendLine("// The types of this assembly that cross the wire as JSON: the applications that reference it declare them in their JSON context.");
        builder.AppendLine("#pragma warning disable");
        foreach (var type in types)
        {
            builder.Append("[assembly: global::").Append(ManifestAttribute).Append("(typeof(").Append(type).AppendLine("))]");
        }

        return builder.ToString();
    }
}
