using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Controllers;

/// <summary>
///     Warns when an action of a hand-written controller has a body or response type no <c>JsonSerializerContext</c> declares (LPAD1055).
/// </summary>
/// <remarks>
///     <para>
///         MVC keeps its reflection resolver, so the action itself works. ASP.NET Core describes it in an OpenAPI document with the HTTP JSON
///         options though, which LaunchPad takes the reflection resolver out of (ADR 0007), and one type without metadata makes the whole
///         document answer 500. What an action needs metadata for is <see cref="ControllerActionTypes" />.
///     </para>
///     <para>
///         It runs where LaunchPad's ASP.NET Core package, which takes the resolver out, is referenced, unless the project keeps the resolver
///         (<c>LaunchPadAspNetCoreJsonReflection=true</c>) or turned the check of LPAD1030 off (<c>LaunchPadApiRequireJsonContext=false</c>).
///         A type is reported once for each controller, at the first place that names it.
///     </para>
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ControllerJsonMetadataAnalyzer : DiagnosticAnalyzer
{
    private const string AspNetCoreAssembly = "Rocket.Surgery.LaunchPad.AspNetCore";
    private const string KeepReflectionProperty = "build_property.LaunchPadAspNetCoreJsonReflection";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [ApiDiagnostics.ControllerJsonMetadataMissing];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        var compilation = context.Compilation;
        if (!UsesJsonOptions(compilation, context.Options.AnalyzerConfigOptionsProvider.GlobalOptions)) return;
        if (compilation.GetTypeByMetadataName(KnownNames.ControllerBase) is null) return;

        // Looking through every reference for contexts waits for the first type that needs it. It outlives the action that asks, so it isn't
        // cancelled with it: a Lazy would keep the cancellation.
        var declared = new Lazy<HashSet<string>>(() => new(JsonMetadataCoverage.Covered(compilation, CancellationToken.None), StringComparer.Ordinal));
        context.RegisterSymbolAction(symbol => Analyze(symbol, declared), SymbolKind.NamedType);
    }

    /// <summary>Whether a project is checked: LaunchPad's ASP.NET Core package takes the reflection resolver out of its HTTP JSON options.</summary>
    internal static bool UsesJsonOptions(Compilation compilation, AnalyzerConfigOptions options) =>
        JsonMetadataCoverage.IsRequired(options) && !KeepsReflection(options) && compilation.ReferencedAssemblyNames.Any(assembly => assembly.Name == AspNetCoreAssembly);

    private static bool KeepsReflection(AnalyzerConfigOptions options) =>
        options.TryGetValue(KeepReflectionProperty, out var value) && bool.TryParse(value, out var keep) && keep;

    private static void Analyze(SymbolAnalysisContext context, Lazy<HashSet<string>> declared)
    {
        if (context.Symbol is not INamedTypeSymbol controller || !ControllerActionTypes.IsController(controller)) return;
        var reported = new HashSet<string>(StringComparer.Ordinal);
        foreach (var action in ControllerActionTypes.Actions(controller, context.CancellationToken))
        {
            foreach (var (type, location) in ControllerActionTypes.Read(controller, action, context.CancellationToken))
            {
                var name = type.FullyQualified();
                if (JsonMetadataCoverage.IsLaunchPadType(name) || declared.Value.Contains(name) || !reported.Add(name)) continue;
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        ApiDiagnostics.ControllerJsonMetadataMissing,
                        location,
                        ImmutableDictionary<string, string?>.Empty.Add(JsonMetadataCoverage.TypeProperty, name),
                        JsonMetadataCoverage.Display(name),
                        controller.Name,
                        action.Name
                    )
                );
            }
        }
    }
}
