using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Http;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts;

/// <summary>
///     Reports the host-level rules once per host, whatever its transport: the host must be partial (static for Minimal API), its transport must
///     be inferable (with the transport's library referenced), host settings must apply, and a library's HTTP host needs OpenAPI for a document to
///     describe its operations. The generators report an attribute that says who may call, from where or how often, and that the transport never
///     reads (LPAD1058), except one that another generator writes, which only an analyzer sees.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OperationHostAnalyzer : DiagnosticAnalyzer
{
    // Foundation's targets make it visible to the compiler, with and without the LaunchPad SDK.
    private const string EnableOpenApiProperty = "build_property.LaunchPadEnableOpenApi";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        ApiDiagnostics.HostMustBePartial, ApiDiagnostics.HostTransportUnknown, ApiDiagnostics.HostSettingNotApplicable, ApiDiagnostics.HostAuthorizationIgnored,
        ApiDiagnostics.LibraryWithoutOpenApi,
    ];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        if (context.Symbol is not INamedTypeSymbol host) return;
        var entries = host.GetAttributes().Where(a => a.AttributeClass is { } c && c.Is(KnownNames.OperationAttribute)).ToArray();
        if (entries.Length == 0) return;

        var location = host.Locations.FirstOrDefault() ?? Location.None;
        var (kind, problem) = HostInference.Infer(host, context.Compilation);
        if (kind == HostKind.Unknown)
        {
            context.ReportDiagnostic(Diagnostic.Create(ApiDiagnostics.HostTransportUnknown, location, host.Name, problem));
            return;
        }

        if (kind == HostKind.GraphQLQuery)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    ApiDiagnostics.HostTransportUnknown,
                    location,
                    host.Name,
                    "GraphQL query hosts aren't generated: queries usually return IQueryable for paging, filtering and projections, so write them by hand; list mutations on a *Mutations host"
                )
            );
            return;
        }

        // Only the declarations the user wrote: the generated part is always `static partial`, which would make any host look right.
        var declarations = host.DeclaringSyntaxReferences
                               .Where(r => !r.SyntaxTree.IsGenerated(context.CancellationToken))
                               .Select(r => r.GetSyntax(context.CancellationToken))
                               .OfType<TypeDeclarationSyntax>()
                               .ToArray();
        var isPartial = declarations.All(d => d.Modifiers.Any(SyntaxKind.PartialKeyword));
        var needsStatic = kind == HostKind.MinimalApi;
        var isStatic = declarations.Any(d => d.Modifiers.Any(SyntaxKind.StaticKeyword));
        if (!isPartial || needsStatic && !isStatic || host.ContainingType is { })
        {
            var requirement = host.ContainingType is { } ? "a top-level partial class" : needsStatic ? "static partial" : "partial";
            context.ReportDiagnostic(Diagnostic.Create(ApiDiagnostics.HostMustBePartial, location, ImmutableDictionary<string, string?>.Empty.Add("static", needsStatic ? "true" : "false"), host.Name, requirement));
        }

        if (IsNotDescribed(kind, context.Compilation, context.Options.AnalyzerConfigOptionsProvider.GlobalOptions))
        {
            context.ReportDiagnostic(Diagnostic.Create(ApiDiagnostics.LibraryWithoutOpenApi, location, host.Name, context.Compilation.AssemblyName));
        }

        foreach (var (attribute, arguments) in HostAuthorization.IgnoredAttributes(host, kind, entries))
        {
            var application = attribute.ApplicationSyntaxReference;
            var isInGeneratedCode = application?.SyntaxTree.IsGenerated(context.CancellationToken) == true;
            if (!isInGeneratedCode && !IsGenerated(attribute.AttributeClass!, context.CancellationToken)) continue;
            // An analyzer can't report in generated code.
            var at = isInGeneratedCode ? location : application?.GetSyntax(context.CancellationToken).GetLocation() ?? location;
            context.ReportDiagnostic(Diagnostic.Create(ApiDiagnostics.HostAuthorizationIgnored, at, arguments));
        }

        foreach (var attribute in host.GetAttributes().Where(a => a.AttributeClass.Is(KnownNames.OperationHostAttribute)).Concat(entries))
        {
            foreach (var setting in AttributeSettings.Of(attribute).Keys)
            {
                if (SettingEffects.WhyNone(kind, setting) is not { } reason) continue;
                var at = SettingLocation(attribute, setting, context.CancellationToken) ?? location;
                context.ReportDiagnostic(Diagnostic.Create(ApiDiagnostics.HostSettingNotApplicable, at, setting, Written(attribute), host.Name, kind.Describe(), reason));
            }
        }
    }

    // The attribute as it is written: [OperationHost], or [Operation<EditRocket.Request>].
    private static string Written(AttributeData attribute) =>
        AttributeSettings.NameOf(attribute.AttributeClass!)
      + ( attribute.AttributeClass!.TypeArguments is [var request] ? $"<{request.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}>" : "" );

    // Null in generated code, where an analyzer can't report. The attribute of a type in source has syntax, and a setting that was read a name in it.
    private static Location? SettingLocation(AttributeData attribute, string setting, CancellationToken cancellationToken)
    {
        var syntax = attribute.ApplicationSyntaxReference!.GetSyntax(cancellationToken);
        return syntax.SyntaxTree.IsGenerated(cancellationToken)
            ? null
            : syntax.DescendantNodes().OfType<NameEqualsSyntax>().Where(name => name.Name.Identifier.ValueText == setting).Select(static name => name.Parent!.GetLocation()).FirstOrDefault();
    }

    // The descriptions of a host's operations and the registration of their documents are written into the project that declares it, and only
    // where that references OpenAPI. An application without OpenAPI has no documents at all, which is its own choice; in a library nothing shows.
    private static bool IsNotDescribed(HostKind kind, Compilation compilation, AnalyzerConfigOptions options) =>
        kind is HostKind.MinimalApi or HostKind.Controller
     && compilation.GetTypeByMetadataName(OpenApiEmit.TransformerContext) is null
     && !( options.TryGetValue(EnableOpenApiProperty, out var enabled) && enabled.Equals("false", StringComparison.OrdinalIgnoreCase) )
     && !ProjectKind.IsApplication(compilation, options)
     && !ProjectKind.IsTestProject(options)
     // Without the mediator the host serves nothing (LPAD1002).
     && Requests.HasMediator(compilation);

    // Whether another generator writes an attribute, or anything it derives from: without it the generators can't tell what the attribute is.
    private static bool IsGenerated(INamedTypeSymbol attribute, CancellationToken cancellationToken)
    {
        for (var current = attribute; current is { }; current = current.BaseType)
        {
            if (current.DeclaringSyntaxReferences.Any(r => r.SyntaxTree.IsGenerated(cancellationToken))) return true;
        }

        return attribute.AllInterfaces.Any(i => i.DeclaringSyntaxReferences.Any(r => r.SyntaxTree.IsGenerated(cancellationToken)));
    }
}
