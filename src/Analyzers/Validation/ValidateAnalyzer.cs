using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation;

/// <summary>
///     LPAD3002: a member carries one of LaunchPad's rule attributes, and the type that declares it does not say <c>[Validate]</c>. The
///     attributes of such a type are not read, so the rule would silently not be checked.
/// </summary>
/// <remarks>
///     Only LaunchPad's own attributes are reported: a <c>System.ComponentModel.DataAnnotations</c> attribute on a type that doesn't say
///     <c>[Validate]</c> is what an Entity Framework entity or an API client has, and means something else there.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ValidateAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Diagnostics.ValidateMissing];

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
        if (type.TypeKind is not ( TypeKind.Class or TypeKind.Struct or TypeKind.Interface ) || ValidationSymbols.IsValidated(type)) return;

        foreach (var member in ValidationSymbols.DeclaredMembers(type))
        {
            if (!ValidationSymbols.HasLaunchPadRule(member)) continue;
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.ValidateMissing, type.Locations.FirstOrDefault(), type.Name, member.Name));
            return;
        }
    }
}
