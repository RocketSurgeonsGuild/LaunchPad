using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>
///     Reports what is wrong with an event host, the events it lists and a type marked <c>[Event]</c> (LPAD4001 and up), read as the generators read them. Two hosts with one
///     route (LPAD4008) or topic (LPAD4033) and an event no JSON context declares (LPAD1030) take more than one host, and the generators report
///     them. They report a setting they can't read (LPAD4012) as well: an analyzer runs after every generator, so it can read a
///     constant that one of them writes.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EventHostAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        EventDiagnostics.HostMustBeStaticPartial, EventDiagnostics.PackageNotReferenced, EventDiagnostics.EventListedTwice, EventDiagnostics.EventNameNotValid,
        EventDiagnostics.EventNameNotUnique, EventDiagnostics.TypeNotAnEvent, EventDiagnostics.VersionNotValid, EventDiagnostics.HostSendsNothing,
        EventDiagnostics.AnonymousWithAuthorization, EventDiagnostics.HostAuthorizationIgnored, EventDiagnostics.DbContextNotFound, EventDiagnostics.NotADbContext, EventDiagnostics.TopicNameNotValid,
        EventDiagnostics.SettingNotUsed, EventDiagnostics.EventNameDiffersOnlyInCase, EventDiagnostics.ReceivedRequestNotFound,
        EventDiagnostics.ReceivedRequestNotUnique, EventDiagnostics.SubscriptionNotValid, EventDiagnostics.TransportReceivesNothing,
        EventDiagnostics.InboxDbContextNotFound, EventDiagnostics.InboxPackageNotReferenced, EventDiagnostics.EventMustBePartial, EventDiagnostics.SentTypeNotMarked,
    ];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        // LPAD7001 says that what is declared for events does nothing where they are off.
        context.RegisterCompilationStartAction(
            static start =>
            {
                if (start.Compilation.Has(Feature.Events)) start.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
            }
        );
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        if (context.Symbol is not INamedTypeSymbol type) return;
        if (EventHostReader.EventAttribute(type) is { } && !type.IsStatic && !EventGenerator.IsImplemented(type) && ContainingTypes.NotPartial(type).ToArray() is { Length: > 0 } notPartial)
        {
            var names = string.Join(" and ", notPartial.Select(static t => t.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
            context.ReportDiagnostic(Diagnostic.Create(EventDiagnostics.EventMustBePartial, type.Locations.FirstOrDefault(), type.Name, names));
        }

        if (type.TypeKind is not TypeKind.Class) return;
        if (EventNames.EventHost(type) is { })
        {
            EventHostReader.Read(type, context.Compilation, context.ReportDiagnostic, context.CancellationToken);
        }
        else if (EventNames.Listings(type).Any())
        {
            context.ReportDiagnostic(Diagnostic.Create(EventDiagnostics.HostSendsNothing, type.Locations.FirstOrDefault(), type.Name, "lists events but has no [EventHost]"));
        }
    }
}
