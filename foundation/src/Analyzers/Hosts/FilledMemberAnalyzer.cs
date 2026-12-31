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
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.Property);
        context.RegisterSymbolAction(AnalyzeUnseen, SymbolKind.Property, SymbolKind.Field);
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

    private static void AnalyzeUnseen(SymbolAnalysisContext context)
    {
        if (context.Symbol is { IsStatic: true } or IFieldSymbol { AssociatedSymbol: { } } || !FillingReader.IsSetUnseen(context.Symbol)) return;
        var type = context.Symbol switch
        {
            IPropertySymbol property => property.Type,
            IFieldSymbol field => field.Type,
            _ => null,
        };
        if (context.Symbol is IPropertySymbol marked && ServerFilled.Attribute(marked) is { })
        {
            // One that isn't public is reported as such.
            if (marked.DeclaredAccessibility == Accessibility.Public) Report(marked, "it");
        }
        else if (type is { } && FillingReader.MarkedInside(new([type])).Select(static m => m.Symbol).FirstOrDefault() is { } inside)
        {
            Report(inside, $"{context.Symbol.ContainingType.Name}.{context.Symbol.Name}, which has it,");
        }

        void Report(IPropertySymbol member, string what) =>
            context.ReportDiagnostic(Diagnostic.Create(ApiDiagnostics.FilledMemberSetUnseen, context.Symbol.Locations.FirstOrDefault() ?? Location.None, member.ContainingType.ToDisplayString(), member.Name, what));
    }
}
