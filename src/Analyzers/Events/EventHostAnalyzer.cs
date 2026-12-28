using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Reports what is wrong with an event host and the events it lists (LPAD4001 and up), read as the generators read them. Two hosts with one
///     route (LPAD4008) or topic (LPAD4033) and an event no JSON context declares (LPAD1030) take more than one host, and the generators report
///     them.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EventHostAnalyzer : DiagnosticAnalyzer
{
    /// <summary>What <see cref="AddOutboxToModelCodeFix" /> reads: the metadata name of the DbContext, when it is in the project.</summary>
    internal const string DbContextProperty = "DbContext";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        EventDiagnostics.HostMustBeStaticPartial, EventDiagnostics.PackageNotReferenced, EventDiagnostics.EventListedTwice, EventDiagnostics.EventNameNotValid,
        EventDiagnostics.EventNameNotUnique, EventDiagnostics.TypeNotAnEvent, EventDiagnostics.VersionNotValid, EventDiagnostics.HostSendsNothing,
        EventDiagnostics.AnonymousWithAuthorization, EventDiagnostics.DbContextNotFound, EventDiagnostics.NotADbContext, EventDiagnostics.TopicNameNotValid,
        EventDiagnostics.SettingNotUsed, EventDiagnostics.EventNameDiffersOnlyInCase, EventDiagnostics.FactoryLeavesOutTheOutbox,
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
        if (context.Symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class } type) return;
        if (EventNames.EventHost(type) is { })
        {
            EventHostReader.Read(type, context.Compilation, context.ReportDiagnostic, context.CancellationToken);
            ReportReferencedFactory(context, type);
        }
        else if (EventNames.Listings(type).Any())
        {
            context.ReportDiagnostic(Diagnostic.Create(EventDiagnostics.HostSendsNothing, type.Locations.FirstOrDefault(), type.Name, "lists events with [Sends<T>] but has no [EventHost]"));
        }

        ReportFactory(context, type);
    }

    // A factory of the project is reported itself, whichever project its DbContext is in.
    private static void ReportFactory(SymbolAnalysisContext context, INamedTypeSymbol type)
    {
        foreach (var dbContext in DesignTimeFactoryReader.Contexts(type, context.Compilation))
        {
            var host = EventHostReader.Types(context.Compilation.Assembly.GlobalNamespace, context.CancellationToken)
                                      .FirstOrDefault(t => SymbolEqualityComparer.Default.Equals(EventHostReader.OutboxContext(t, context.Compilation, context.CancellationToken), dbContext));
            if (host is null
             || DesignTimeFactoryReader.AppliesTheJoints(type, context.Compilation, context.CancellationToken)
             || !DesignTimeFactoryReader.LeavesOutTheOutbox(dbContext, context.Compilation, context.CancellationToken))
            {
                continue;
            }

            var properties = SymbolEqualityComparer.Default.Equals(dbContext.ContainingAssembly, context.Compilation.Assembly)
                ? ImmutableDictionary<string, string?>.Empty.Add(DbContextProperty, dbContext.MetadataName())
                : [];
            context.ReportDiagnostic(Diagnostic.Create(EventDiagnostics.FactoryLeavesOutTheOutbox, type.Locations.FirstOrDefault(), properties, type.Name, dbContext.Name, host.Name));
        }
    }

    // The build of a library with the DbContext and its factory knows of no event host, so the host's own build reports it, on the host.
    private static void ReportReferencedFactory(SymbolAnalysisContext context, INamedTypeSymbol host)
    {
        var compilation = context.Compilation;
        if (EventHostReader.OutboxContext(host, compilation, context.CancellationToken) is not { } dbContext
         || SymbolEqualityComparer.Default.Equals(dbContext.ContainingAssembly, compilation.Assembly)
         || compilation.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.DbContext") is not { } entityFramework
         || !DesignTimeFactoryReader.LeavesOutTheOutbox(dbContext, compilation, context.CancellationToken))
        {
            return;
        }

        var factory = EventHostReader.EntityFrameworkAssemblies(compilation, entityFramework)
                                     .SelectMany(a => EventHostReader.Types(a.GlobalNamespace, context.CancellationToken))
                                     .FirstOrDefault(t => DesignTimeFactoryReader.Contexts(t, compilation).Contains(dbContext, SymbolEqualityComparer.Default));
        if (factory is null) return;
        context.ReportDiagnostic(Diagnostic.Create(EventDiagnostics.FactoryLeavesOutTheOutbox, host.Locations.FirstOrDefault(), factory.ToDisplayString(), dbContext.Name, host.Name));
    }
}
