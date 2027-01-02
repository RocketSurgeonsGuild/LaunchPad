using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>
///     The incremental pipeline the event host generators share. As <see cref="HostPipeline" /> does, it finds the hosts by their attribute and
///     then reads them against the current compilation, since a listed event can change in another file than the host. What it reads is compared
///     by its value, and code is written from <see cref="Hosts" />, which has no positions: only when a host or an event it lists changed.
/// </summary>
internal static class EventHostPipeline
{
    /// <summary>The models of the hosts that were read, which files are written from.</summary>
    /// <param name="readings">The hosts.</param>
    /// <param name="transport">The transport whose hosts to take.</param>
    public static IncrementalValueProvider<EquatableArray<EventHostModel>> Hosts(IncrementalValueProvider<EquatableArray<EventHostReading>> readings, EventTransportKind transport) =>
        readings.Select((hosts, _) => hosts.Select(static reading => reading.Host).Where(host => host.Transport == transport).ToEquatableArray());

    /// <summary>The event hosts code can be generated for, ordered by name, with the positions of what they list.</summary>
    public static IncrementalValueProvider<EquatableArray<EventHostReading>> Readings(IncrementalGeneratorInitializationContext context) =>
        Names(context)
               .Combine(context.CompilationProvider)
               .Combine(Documentation.Provider(context))
               .Select(
                    static (pair, cancellationToken) =>
                    {
                        var ((names, compilation), entries) = pair;
                        var documentation = Documentation.ById(entries);
                        return names.Select(name => compilation.Assembly.GetTypeByMetadataName(name))
                                    .OfType<INamedTypeSymbol>()
                                    // EventHostAnalyzer reports what is wrong with a host, and EventHostsGenerator what only a generator can tell.
                                    .Select(host => EventHostReader.Read(host, compilation, null, cancellationToken, documentation))
                                    .OfType<EventHostReading>()
                                    .Where(reading => reading.Host.Transport != EventTransportKind.AzureServiceBus || compilation.Has(Feature.EventsAzureServiceBus))
                                    .ToEquatableArray();
                    }
                )
               .WithTrackingName("EventHosts");

    /// <summary>The settings the generators can't read, which keep their hosts, or the events they are about, out of <see cref="Hosts" />.</summary>
    public static IncrementalValueProvider<EquatableArray<UnreadableSetting>> UnreadableSettings(IncrementalGeneratorInitializationContext context) =>
        Names(context)
               .Combine(context.CompilationProvider)
               .Select(
                    static (pair, cancellationToken) => pair.Left.Select(name => pair.Right.Assembly.GetTypeByMetadataName(name))
                                                            .OfType<INamedTypeSymbol>()
                                                            .SelectMany(host => EventHostReader.UnreadableSettings(host, cancellationToken))
                                                            // Several hosts can list an event whose name can't be read.
                                                            .Distinct()
                                                            .ToEquatableArray()
                )
               .WithTrackingName("EventHostUnreadableSettings");

    private static IncrementalValueProvider<EquatableArray<string>> Names(IncrementalGeneratorInitializationContext context) =>
        context.SyntaxProvider.ForAttributeWithMetadataName(
                    EventNames.EventHostAttribute,
                    static (node, _) => node is ClassDeclarationSyntax && node.Has(Feature.Events),
                    static (host, _) => ( (INamedTypeSymbol)host.TargetSymbol ).MetadataName()
                )
               .Collect()
               .Select(static (hosts, _) => hosts.Distinct().OrderBy(n => n, StringComparer.Ordinal).ToEquatableArray())
               .WithTrackingName("EventHostNames");
}
