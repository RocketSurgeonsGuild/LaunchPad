using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation;

/// <summary>
///     LPAD3001: in a type that has rules, a member whose own type has rules (or a collection of one) and that says neither
///     <c>[ValidateNested]</c> nor <c>[SkipValidation]</c>. Nested validation is asked for, never assumed, so the member's rules would silently
///     not be applied.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NestedValidationAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Diagnostics.NestedValidationNotDecided];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(
            static start =>
            {
                if (!ValidationSymbols.IsEnabled(start.Options.AnalyzerConfigOptionsProvider.GlobalOptions) || !ValidationSymbols.HasRuntime(start.Compilation)) return;
                start.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
            }
        );
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind is not ( TypeKind.Class or TypeKind.Struct ) || !ValidationSymbols.HasRules(type)) return;

        foreach (var member in ValidationSymbols.Members(type))
        {
            // Only what the type declares: what it inherits is reported on the type that declares it.
            if (!SymbolEqualityComparer.Default.Equals(member.ContainingType, type)) continue;
            if (ValidationSymbols.DecidesNestedValidation(member)) continue;

            var memberType = ValidationSymbols.TypeOf(member);
            var target = ValidationSymbols.Underlying(ValidationSymbols.ItemType(memberType) ?? memberType);
            if (!ValidationSymbols.HasRules(target)) continue;

            var location = member is IPropertySymbol property && ValidationSymbols.PrimaryParameter(property) is { } parameter
                ? parameter.Locations.FirstOrDefault()
                : member.Locations.FirstOrDefault();
            context.ReportDiagnostic(
                Diagnostic.Create(
                    Diagnostics.NestedValidationNotDecided,
                    location,
                    member.Name,
                    ( ValidationSymbols.ItemType(memberType) is null ? "" : "collection of " ) + target.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                )
            );
        }
    }
}
