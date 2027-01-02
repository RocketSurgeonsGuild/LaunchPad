using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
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
    private static readonly SymbolDisplayFormat FullyQualified = SymbolDisplayFormat.FullyQualifiedFormat;

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var types = context.SyntaxProvider
                           .CreateDeclarationProvider(
                                static (node, _) => node is TypeDeclarationSyntax declaration
                                 && ( declaration.BaseList is { } || declaration.AttributeLists.Count > 0 )
                                 && node.Has(Feature.JsonContexts),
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
            if (Pages.ItemOf(unwrapped) is { } item) Add(item);
        }

        foreach (var listing in events) Add(listing);
        if (type.MayHave("IncludeInJsonContext", "Event") && type.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() is IncludeAttribute or EventNames.EventAttribute)) Add(type);

        foreach (var tracking in type.AllInterfaces.Where(implemented => implemented.Is(PropertyTracking)))
        {
            Add(type);
            Add(tracking.TypeArguments[0]);
        }

        // An event an application receives is read with its own type, which its host lists.
        if (type.AllInterfaces.Any(i => i.Is(EventNames.ReceivedEvent))) return string.Join("\n", listed);

        foreach (var (shape, answer) in Requests.All(type))
        {
            Add(type);
            if (answer is not { } response) continue;
            // A union response travels as its cases, never as the union: the transports write the value case, and an error case as its
            // transport's error shape. An error case that is one of LaunchPad's standard problems needs no listing, as every transport writes
            // it as problem details; a custom one's members do.
            if (UnionResults.TryRead(response, out _, out var cases, out _))
            {
                var value = UnionResults.ValueCase(cases);
                if (!UnionResults.AnswersNothing(shape, value)) Add(Unwrap(value));
                foreach (var error in cases.Where(unionCase => !SymbolEqualityComparer.IncludeNullability.Equals(unionCase, value)).Select(Unwrap))
                {
                    if (!UnionResults.IsUnit(error) && !UnionResults.IsProblem(error)) Add(error);
                }
            }
            else if (!UnionResults.AnswersNothing(shape, response))
            {
                Add(response);
                // A stream is described as IAsyncEnumerable<T> (the OpenAPI document reads its metadata), and written item by item.
                if (shape is MediatorRequestShape.Stream
                 && compilation.GetTypeByMetadataName("System.Collections.Generic.IAsyncEnumerable`1") is { } asyncEnumerable)
                {
                    Add(asyncEnumerable.Construct(Unwrap(response)));
                }
            }
        }

        return string.Join("\n", listed);
    }

    private static ITypeSymbol Unwrap(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var underlying] }
            ? underlying
            : type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);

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
        return type is IArrayTypeSymbol array
            ? IsPublic(array.ElementType)
            : type is INamedTypeSymbol named ? ContainingTypes.SelfAndAround(named).All(static z => z.DeclaredAccessibility == Accessibility.Public) && named.TypeArguments.All(a => a.SpecialType != SpecialType.None || IsPublic(a)) : type.SpecialType != SpecialType.None;
    }

    private static string Emit(IEnumerable<string> types)
    {
        var writer = new SourceWriter();
        writer.Line("// <auto-generated/>");
        writer.Line("// The types of this assembly that cross the wire as JSON: the applications that reference it declare them in their JSON context.");
        writer.Line("#pragma warning disable");
        foreach (var type in types)
        {
            writer.Line($"[assembly: global::{ManifestAttribute}(typeof({type}))]");
        }

        return writer.ToString();
    }
}
