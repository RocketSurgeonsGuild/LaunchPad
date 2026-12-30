using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Controllers;
using Rocket.Surgery.LaunchPad.Analyzers.Json;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.MinimalApi;

/// <summary>
///     Warns when a hand-written Minimal API endpoint (<c>app.MapGet("/status", () => new Status("ok"))</c>) has a body or response type no
///     <c>JsonSerializerContext</c> declares: the LPAD1030 of the endpoints LaunchPad doesn't generate.
/// </summary>
/// <remarks>
///     <para>
///         ASP.NET Core asks the HTTP JSON options for the metadata of a body, and of what a handler returns, when it builds the endpoint. It builds
///         every endpoint of an application together, so one type without metadata makes all of them answer 500. What a typed result writes it asks
///         for when the endpoint answers, and when an OpenAPI document describes it. A form mapped to an object needs it for the document alone, so it
///         is reported where the project serves one. What a handler needs metadata for is <see cref="EndpointHandler" />.
///     </para>
///     <para>
///         It runs where LPAD1055 does, and says nothing for a host LaunchPad's joints aren't applied to or a project that adds a resolver other than
///         a context (<see cref="JsonOptionsUsage" />). An endpoint in a library may use every type of the manifests its application's JSON context is
///         written from.
///     </para>
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EndpointJsonMetadataAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [ApiDiagnostics.EndpointJsonMetadataMissing, ApiDiagnostics.EndpointFormMetadataMissing, ApiDiagnostics.EndpointReturnsStream];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        if (!ControllerJsonMetadataAnalyzer.UsesJsonOptions(context.Compilation, context.Options.AnalyzerConfigOptionsProvider.GlobalOptions)) return;
        var compilation = context.Compilation;
        var isApplication = compilation.Options.OutputKind is OutputKind.ConsoleApplication or OutputKind.WindowsApplication;

        // Looking through the references, and then through the source, waits for the first type that needs it. Both outlive the action that asks, so
        // they aren't cancelled with it: a Lazy would keep the cancellation.
        var declared = new Lazy<HashSet<string>>(() => new(JsonMetadataCoverage.Covered(compilation, CancellationToken.None, !isApplication), StringComparer.Ordinal));
        var usage = new Lazy<JsonOptionsUsage>(() => JsonOptionsUsage.Read(compilation, CancellationToken.None));
        context.RegisterOperationAction(operation => Analyze(operation, declared, usage, isApplication), OperationKind.Invocation);
    }

    private static void Analyze(OperationAnalysisContext context, Lazy<HashSet<string>> declared, Lazy<JsonOptionsUsage> usage, bool isApplication)
    {
        var call = (IInvocationOperation)context.Operation;
        if (EndpointHandler.Find(call, out var handler) is not { } method) return;
        var reported = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (type, location, failsWhenBuilt, isBody, isForm) in EndpointHandler.Read(call, handler!, method, IsService, context.CancellationToken))
        {
            var name = type.FullyQualified();
            if (IsDeclared(type) || !reported.Add(name)) continue;
            if (usage.Value.HasOtherResolvers || !usage.Value.CoversHostOf(call.Syntax, isApplication)) return;
            if (usage.Value.HasConverterResolver && usage.Value.Registers(type)) continue;
            // [FromBody] MemoryStream can't work either, but it isn't what the message about a returned stream says.
            if (isBody && EndpointHandler.IsStream(type)) continue;
            var isDescribed = EndpointHandler.CanBeDescribed(call) && usage.Value.DescribesEndpoints;
            if (isForm)
            {
                if (isDescribed) context.ReportDiagnostic(Missing(ApiDiagnostics.EndpointFormMetadataMissing, type, call, location, "the OpenAPI document that describes the endpoint answers 500", context.Compilation));
                continue;
            }

            var isFiltered = !isBody && EndpointFilters.MayApplyTo(call, usage.Value.HasSharedFilters);
            if (isFiltered && ( EndpointHandler.IsStream(type) || !isDescribed )) continue;
            var consequence = isFiltered ? "the OpenAPI document that describes the endpoint answers 500"
                : failsWhenBuilt ? "ASP.NET Core can't build the endpoint and every endpoint of the application can answer 500"
                : "the endpoint answers 500";
            context.ReportDiagnostic(EndpointHandler.IsStream(type) ? Stream(type, call, location) : Missing(ApiDiagnostics.EndpointJsonMetadataMissing, type, call, location, consequence, context.Compilation));
        }

        bool IsDeclared(ITypeSymbol type) => type.FullyQualified() is var name && ( JsonMetadataCoverage.IsLaunchPadType(name) || declared.Value.Contains(name) );

        // What is declared is no service as far as this check goes, which saves looking for the services of the project.
        bool IsService(ITypeSymbol type) => !IsDeclared(type) && usage.Value.Registers(type);
    }

    private static Diagnostic Stream(ITypeSymbol type, IInvocationOperation call, Location location) =>
        Diagnostic.Create(ApiDiagnostics.EndpointReturnsStream, location, JsonMetadataCoverage.Display(type.FullyQualified()), EndpointHandler.Name(call));

    private static Diagnostic Missing(DiagnosticDescriptor descriptor, ITypeSymbol type, IInvocationOperation call, Location location, string consequence, Compilation compilation)
    {
        var name = type.FullyQualified();
        var display = JsonMetadataCoverage.Display(name);
        var canBeDeclared = CanBeDeclared(type, compilation);
        return Diagnostic.Create(
            descriptor,
            location,
            // The code fix reads the type from the properties, and offers nothing without one.
            canBeDeclared ? ImmutableDictionary<string, string?>.Empty.Add(JsonMetadataCoverage.TypeProperty, name) : [],
            display,
            EndpointHandler.Name(call),
            consequence,
            canBeDeclared
                ? $"add [JsonSerializable(typeof({display}))] to a context (a nested type needs a TypeInfoPropertyName) and chain the context with AddJsonTypeInfoResolver or ConfigureHttpJsonOptions"
                : "a context can't name this type, so use a record or a class that is internal or public, and declare that"
        );
    }

    // An anonymous type has no name, and a private or file-local one has none outside its class or file.
    private static bool CanBeDeclared(ITypeSymbol type, Compilation compilation) =>
        type switch
        {
            IArrayTypeSymbol array => CanBeDeclared(array.ElementType, compilation),
            INamedTypeSymbol named => named is { IsAnonymousType: false, IsFileLocal: false } && compilation.IsSymbolAccessibleWithin(named, compilation.Assembly) && named.TypeArguments.All(a => CanBeDeclared(a, compilation)),
            _ => true,
        };
}
