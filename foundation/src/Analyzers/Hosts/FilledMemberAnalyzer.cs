using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts;

/// <summary>
///     Reports an <c>[ApiIgnore]</c> or <c>[ApiService]</c> on a property no server can fill, as it isn't public or has no getter. It is reported where
///     the property is declared: a host in another project doesn't see one that isn't public, though a serializer does.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FilledMemberAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [ApiDiagnostics.FilledMemberNotPublic];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.Property);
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
}
