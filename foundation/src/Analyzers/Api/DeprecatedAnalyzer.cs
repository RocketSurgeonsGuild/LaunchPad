using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api;

/// <summary>
///     Reports Foundation's <c>[Deprecated]</c> where it is declared: on a type that isn't <c>[Obsolete]</c>, itself or through a type it is
///     nested in (LPAD1052), and with a date that isn't a day or a sunset before the deprecation (LPAD1053). The generators ignore such a
///     <c>[Deprecated]</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DeprecatedAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [ApiDiagnostics.DeprecatedWithoutObsolete, ApiDiagnostics.DeprecatedDatesInvalid];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        if (context.Symbol is not INamedTypeSymbol type) return;
        if (type.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(DeprecatedDates.Attribute)) is not { } deprecated) return;
        var location = deprecated.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).GetLocation() ?? type.Locations.FirstOrDefault() ?? Location.None;
        if (!IsObsolete(type)) context.ReportDiagnostic(Diagnostic.Create(ApiDiagnostics.DeprecatedWithoutObsolete, location, type.ToDisplayString()));
        var (date, sunset, _) = DeprecatedDates.Values(deprecated);
        if (DeprecatedDates.Problem(date, sunset) is { } problem)
            context.ReportDiagnostic(Diagnostic.Create(ApiDiagnostics.DeprecatedDatesInvalid, location, type.ToDisplayString(), problem));
    }

    private static bool IsObsolete(INamedTypeSymbol type)
    {
        for (var current = type; current is { }; current = current.ContainingType)
        {
            if (current.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.ObsoleteAttribute))) return true;
        }

        return false;
    }
}
