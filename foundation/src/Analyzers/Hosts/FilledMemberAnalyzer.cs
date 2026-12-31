using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts;

/// <summary>
///     Reports an <c>[ApiIgnore]</c> or <c>[ApiService]</c> on a property no server can fill, as it isn't public or has no getter, and on one a
///     serializer sets in a way no server sees. It is reported where the property is declared: a host in another project doesn't see what isn't public,
///     though a serializer does.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FilledMemberAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [ApiDiagnostics.FilledMemberNotPublic, ApiDiagnostics.FilledMemberSetUnseen];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.Property);
        context.RegisterCompilationStartAction(
            static start =>
            {
                var unseen = new UnseenMembers(start.Compilation.Assembly);
                start.RegisterSymbolAction(context => AnalyzeUnseen(context, unseen), SymbolKind.NamedType);
            }
        );
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var property = (IPropertySymbol)context.Symbol;
        if (property is { DeclaredAccessibility: Accessibility.Public, GetMethod.DeclaredAccessibility: Accessibility.Public }) return;
        var attribute = property.GetAttributes().Select(static a => a.AttributeClass).FirstOrDefault(static a => a.Is(KnownNames.ApiIgnoreAttribute) || a.Is(KnownNames.ApiServiceAttribute));
        if (attribute is null) return;
        context.ReportDiagnostic(
            Diagnostic.Create(
                ApiDiagnostics.FilledMemberNotPublic,
                property.Locations.FirstOrDefault() ?? Location.None,
                property.ContainingType.ToDisplayString(),
                property.Name,
                attribute.Name[..^nameof(Attribute).Length]
            )
        );
    }

    private static void AnalyzeUnseen(SymbolAnalysisContext context, UnseenMembers unseen)
    {
        if (context.Symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct, IsStatic: false } type) return;
        var reported = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var (marked, through) in unseen.Of(type))
        {
            var isItself = SymbolEqualityComparer.Default.Equals(marked, through);
            // One that isn't public is reported as such.
            if (isItself && marked.DeclaredAccessibility != Accessibility.Public && HasAttribute(marked) || !reported.Add(through)) continue;
            context.ReportDiagnostic(
                Diagnostic.Create(
                    ApiDiagnostics.FilledMemberSetUnseen,
                    Place(type, through),
                    marked.ContainingType.ToDisplayString(),
                    marked.Name,
                    isItself ? "it" : through is INamedTypeSymbol ? $"what the base class of {type.Name} has of it" : $"{type.Name}.{through.Name}, which has it,"
                )
            );
        }
    }

    private static bool HasAttribute(IPropertySymbol property) => property.GetAttributes().Any(static a => a.AttributeClass.Is(KnownNames.ApiIgnoreAttribute) || a.AttributeClass.Is(KnownNames.ApiServiceAttribute));

    // The member where the type itself declares it, and the type for what it inherits or a generator writes.
    private static Location Place(INamedTypeSymbol type, ISymbol member) =>
        ( SymbolEqualityComparer.Default.Equals(member.ContainingType, type) ? member.Locations : [] )
       .Concat(type.Locations)
       .FirstOrDefault(static l => l.SourceTree is { } tree && !tree.FilePath.EndsWith(".g.cs", StringComparison.Ordinal))
     ?? Location.None;
}
