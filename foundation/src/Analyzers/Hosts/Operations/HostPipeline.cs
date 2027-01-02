using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Analyzers.Members;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>
///     The incremental pipeline every transport generator shares.
/// </summary>
/// <remarks>
///     <para>
///         Hosts are found with ForAttributeWithMetadataName. Roslyn remembers which nodes of an unchanged file match, but gives each of them to
///         the transform again after every edit, as what the transform reads from the semantic model may have changed anywhere. So the transform
///         yields only the host's metadata name, which an edit rarely changes.
///     </para>
///     <para>
///         The hosts are then read against the current compilation, after every edit too: a transform on the attribute alone would miss an edit to
///         a listed request type in another file. Only the listed types are looked up, so the step is cheap. What it yields is compared by its
///         value, and what follows it runs only when that changed.
///     </para>
///     <para>
///         <see cref="Readings{THost,TOperation}" /> says where things are, for the diagnostics, and so changes when a line is typed above a host.
///         <see cref="Hosts{THost}" /> has no positions, and is what files are written from.
///     </para>
/// </remarks>
internal static class HostPipeline
{
    /// <summary>The models of the hosts that were read, which files are written from.</summary>
    public static IncrementalValueProvider<EquatableArray<THost>> Hosts<THost>(IncrementalValueProvider<EquatableArray<HostReading<THost>>> readings)
        where THost : HostModel, IEquatable<THost> =>
        readings.Select(static (hosts, _) => hosts.Select(static reading => reading.Host).ToEquatableArray()).WithTrackingName("HostModels");

    /// <summary>The hosts of a transport, with their diagnostics and the positions of what they list.</summary>
    public static IncrementalValueProvider<EquatableArray<HostReading<THost>>> Readings<THost, TOperation>(IncrementalGeneratorInitializationContext context, Transport<THost, TOperation> transport)
        where THost : HostModel<TOperation>, IEquatable<THost>
        where TOperation : OperationModel, IEquatable<TOperation>
    {
        var names = Names(context);
        return names.Combine(context.CompilationProvider)
                    .Combine(Documentation.Provider(context))
                    .Select((pair, cancellationToken) => Read(transport, pair.Left.Left, pair.Left.Right, pair.Right, cancellationToken))
                    .WithTrackingName("Hosts");
    }

    /// <summary>
    ///     What only the declarations of a project say of its hosts: it is read again when one of them changed, and not after every edit. So it can't be
    ///     anything with a position, documentation or the code of a member.
    /// </summary>
    /// <param name="context">The generator's context.</param>
    /// <param name="transport">The transport.</param>
    /// <param name="select">Takes it from the hosts.</param>
    public static IncrementalValueProvider<T> Declared<THost, TOperation, T>(
        IncrementalGeneratorInitializationContext context,
        Transport<THost, TOperation> transport,
        Func<IEnumerable<THost>, T> select
    )
        where THost : HostModel<TOperation>, IEquatable<THost>
        where TOperation : OperationModel, IEquatable<TOperation>
    {
        var read = new ReadOfProject<T>();
        return Names(context)
              .Combine(context.CompilationProvider)
              .Select(
                   (pair, cancellationToken) => read.Of(
                       pair.Right,
                       () => select(Read(transport, pair.Left, pair.Right, EquatableArray<DocumentationEntry>.Empty, cancellationToken).Select(static reading => reading.Host))
                   )
               );
    }

    private static IncrementalValueProvider<EquatableArray<string>> Names(IncrementalGeneratorInitializationContext context) =>
        context.SyntaxProvider.ForAttributeWithMetadataName(KnownNames.OperationAttribute, IsClass, HostName)
               .Collect()
               .Select(static (hosts, _) => hosts.Distinct().OrderBy(n => n, StringComparer.Ordinal).ToEquatableArray())
               .WithTrackingName("HostNames");

    private static EquatableArray<HostReading<THost>> Read<THost, TOperation>(
        Transport<THost, TOperation> transport,
        EquatableArray<string> names,
        Compilation written,
        EquatableArray<DocumentationEntry> documentation,
        CancellationToken cancellationToken
    )
        where THost : HostModel<TOperation>, IEquatable<THost>
        where TOperation : OperationModel, IEquatable<TOperation>
    {
        if (names.IsEmpty) return EquatableArray<HostReading<THost>>.Empty;
        // A request of the project has the members LaunchPad's other generators write as well.
        var compilation = GeneratedParts.Complete(written, cancellationToken);
        var served = names
                    .Select(compilation.GetTypeByMetadataName)
                    .OfType<INamedTypeSymbol>()
                    .Select(host => (Type: host, HostInference.Infer(host, compilation).Kind))
                    .Where(host => transport.Serves(host.Kind) && compilation.Has(host.Kind.Needs()))
                    .ToArray();
        // Another transport's hosts need nothing of this one.
        if (served.Length == 0) return transport.Complete([]).ToEquatableArray();
        var hasMediator = Requests.HasMediator(compilation);
        var referenced = Documentation.ById(documentation);
        var hosts = served.Select(host => HostReader.Read(new HostContext(host.Type, host.Kind, compilation, referenced), transport, hasMediator, cancellationToken)).ToArray();
        return transport.Complete(hosts).ToEquatableArray();
    }

    private static bool IsClass(SyntaxNode node, CancellationToken _) => node is ClassDeclarationSyntax;

    private static string HostName(GeneratorAttributeSyntaxContext context, CancellationToken _) => ( (INamedTypeSymbol)context.TargetSymbol ).MetadataName();
}
