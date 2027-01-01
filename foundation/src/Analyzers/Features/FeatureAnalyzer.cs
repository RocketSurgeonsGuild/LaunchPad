using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Features;

/// <summary>
///     Reports what a project uses of a feature it turned off with <c>LaunchPadEnable{Feature}=false</c>, as nothing is generated for it, and what
///     an application's libraries use of one the application turned off (LPAD7001).
/// </summary>
/// <remarks>
///     A project that turned nothing off is not looked at. Domain primitives have a check of their own in Primitives' analyzers (LPAD2027), as a
///     project can use them without LaunchPad.Foundation.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FeatureAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [FeatureDiagnostics.FeatureIsOff, FeatureDiagnostics.LibraryNeedsFeature];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        var off = context.Compilation.TurnedOff();
        if (off == Feature.None) return;
        context.RegisterSymbolAction(symbol => ReportUse(symbol, off), SymbolKind.NamedType);

        var options = context.Options.AnalyzerConfigOptionsProvider.GlobalOptions;
        if (ProjectKind.IsApplication(context.Compilation, options)) context.RegisterCompilationEndAction(end => ReportLibraries(end, off));
    }

    private static void ReportUse(SymbolAnalysisContext context, Feature off)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        foreach (var feature in FeatureUses.Of(type, context.Compilation).Select(use => use & off).Where(use => use != Feature.None).Select(First).Distinct())
        {
            context.ReportDiagnostic(Diagnostic.Create(FeatureDiagnostics.FeatureIsOff, type.Locations.FirstOrDefault() ?? Location.None, type.Name, FeatureUses.Describe(feature), Generation.Features.PropertyOf(feature)));
        }
    }

    private static void ReportLibraries(CompilationAnalysisContext context, Feature off)
    {
        // LaunchPad's own packages are written for an application that has or hasn't each of them.
        var libraries = context.Compilation.SourceModule.ReferencedAssemblySymbols
                               .Where(static library => !IsLaunchPad(library.Name) && library.Modules.Any(static module => module.ReferencedAssemblies.Any(static z => IsLaunchPad(z.Name))))
                               .OrderBy(static library => library.Name, StringComparer.Ordinal);
        foreach (var library in libraries)
        {
            var uses = AssemblyTypes.Of(library, context.CancellationToken)
                                    .SelectMany(type => FeatureUses.InLibrary(type, context.Compilation).Select(use => (Name: use.Type.ToDisplayString(), Off: use.Feature & off)))
                                    .Where(static use => use.Off != Feature.None)
                                    .Distinct()
                                    .GroupBy(static use => First(use.Off));
            foreach (var use in uses)
            {
                var names = use.Select(static z => z.Name).OrderBy(static name => name, StringComparer.Ordinal).Take(4).ToArray();
                var named = string.Join(", ", names.Take(3)) + ( names.Length > 3 ? " and others" : "" );
                context.ReportDiagnostic(Diagnostic.Create(FeatureDiagnostics.LibraryNeedsFeature, Location.None, library.Name, FeatureUses.Describe(use.Key), named, Generation.Features.PropertyOf(use.Key)));
            }
        }
    }

    private static bool IsLaunchPad(string assembly) => assembly.StartsWith("Rocket.Surgery.LaunchPad.", StringComparison.Ordinal);

    // A controller needs ASP.NET Core and MVC: where both are off, the one that comes first is named.
    private static Feature First(Feature off) => off & (Feature)( -(int)off );
}
