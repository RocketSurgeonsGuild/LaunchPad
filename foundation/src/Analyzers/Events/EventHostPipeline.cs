using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     The incremental pipeline the event host generators share. As <see cref="HostPipeline" /> does, it finds the hosts by their attribute and
///     then reads them against the current compilation, since a listed event can change in another file than the host. Its output is equatable,
///     so code is written again only when a host or an event it lists changed.
/// </summary>
internal static class EventHostPipeline
{
    /// <summary>The event hosts code can be generated for, ordered by name.</summary>
    public static IncrementalValueProvider<EquatableArray<EventHostModel>> Hosts(IncrementalGeneratorInitializationContext context) =>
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
                                    .OfType<EventHostModel>()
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
                    static (node, _) => node is ClassDeclarationSyntax,
                    static (host, _) => ( (INamedTypeSymbol)host.TargetSymbol ).MetadataName()
                )
               .Collect()
               .Select(static (hosts, _) => hosts.Distinct().OrderBy(n => n, StringComparer.Ordinal).ToEquatableArray())
               .WithTrackingName("EventHostNames");
}
