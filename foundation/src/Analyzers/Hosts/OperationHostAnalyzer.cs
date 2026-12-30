using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts;

/// <summary>
///     Reports the host-level rules once per host, whatever its transport: the host must be partial (static for Minimal API), its transport must
///     be inferable (with the transport's library referenced), and host settings must apply. The generators report an attribute that says who
///     may call, from where or how often, and that the transport never reads (LPAD1058), except one that another generator writes, which only an
///     analyzer sees.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OperationHostAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        ApiDiagnostics.HostMustBePartial, ApiDiagnostics.HostTransportUnknown, ApiDiagnostics.HostSettingNotApplicable, ApiDiagnostics.HostAuthorizationIgnored,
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

        foreach (var (attribute, arguments) in HostAuthorization.IgnoredAttributes(host, kind, entries))
        {
            var application = attribute.ApplicationSyntaxReference;
            var isInGeneratedCode = application?.SyntaxTree.IsGenerated(context.CancellationToken) == true;
            if (!isInGeneratedCode && !IsGenerated(attribute.AttributeClass!, context.CancellationToken)) continue;
            // An analyzer can't report in generated code.
            var at = isInGeneratedCode ? location : application?.GetSyntax(context.CancellationToken).GetLocation() ?? location;
            context.ReportDiagnostic(Diagnostic.Create(ApiDiagnostics.HostAuthorizationIgnored, at, arguments));
        }

        var settings = host.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.OperationHostAttribute));
        if (settings is null) return;
        foreach (var setting in AttributeSettings.Of(settings).Keys)
        {
            var applies = setting switch
            {
                "RoutePrefix" or "Version" or "VersionInQueryString" => kind is HostKind.MinimalApi or HostKind.Controller,
                // A proto-first service is named by its .proto.
                "Group" => kind != HostKind.GrpcProtoService,
                _ => true,
            };
            if (!applies)
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(ApiDiagnostics.HostSettingNotApplicable, settings.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? location, setting, host.Name, kind.Describe())
                );
            }
        }
    }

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
