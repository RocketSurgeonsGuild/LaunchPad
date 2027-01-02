using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Analyzers;

/// <summary>
///     LPAD2027: a domain primitive in a project that turned them off with <c>LaunchPadEnablePrimitives=false</c>, and a library with domain
///     primitives in an application that did.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FeatureAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [AnalyzerDiagnostics.PrimitivesAreOff, AnalyzerDiagnostics.LibraryHasPrimitives];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(
            static start =>
            {
                if (start.Compilation.Has(Feature.Primitives)) return;
                start.RegisterSymbolAction(ReportDeclaration, SymbolKind.NamedType);
                if (start.Compilation.Options.OutputKind is OutputKind.ConsoleApplication or OutputKind.WindowsApplication) start.RegisterCompilationEndAction(ReportLibraries);
            }
        );
    }

    private static void ReportDeclaration(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (PrimitiveSymbols.GetDeclaration(type) is null) return;
        context.ReportDiagnostic(Diagnostic.Create(AnalyzerDiagnostics.PrimitivesAreOff, type.Locations.FirstOrDefault() ?? Location.None, type.Name));
    }

    private static void ReportLibraries(CompilationAnalysisContext context)
    {
        if (context.Compilation.GetTypeByMetadataName("Rocket.Surgery.LaunchPad.Primitives.IDomainPrimitive`1") is not { } domainPrimitive) return;
        foreach (var library in context.Compilation.SourceModule.ReferencedAssemblySymbols.OrderBy(static z => z.Name, StringComparer.Ordinal))
        {
            if (!library.Modules.Any(module => module.ReferencedAssemblies.Any(z => z.Name == domainPrimitive.ContainingAssembly.Name))) continue;
            var names = AssemblyTypes.Of(library, context.CancellationToken)
                                     .Where(static type => type.TypeKind is TypeKind.Class or TypeKind.Struct)
                                     .Where(type => type.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, domainPrimitive)))
                                     .Select(static type => type.ToDisplayString())
                                     .OrderBy(static name => name, StringComparer.Ordinal)
                                     .Take(4)
                                     .ToArray();
            if (names.Length == 0) continue;
            var named = string.Join(", ", names.Take(3)) + ( names.Length > 3 ? " and others" : "" );
            context.ReportDiagnostic(Diagnostic.Create(AnalyzerDiagnostics.LibraryHasPrimitives, Location.None, library.Name, named));
        }
    }
}
