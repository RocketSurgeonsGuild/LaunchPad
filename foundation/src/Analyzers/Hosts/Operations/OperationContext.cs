using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>An operation host while it is read: what was written, and where its diagnostics go.</summary>
internal sealed class HostContext(INamedTypeSymbol host, HostKind kind, Compilation compilation, IReadOnlyDictionary<string, DocumentationEntry> documentation)
{
    /// <summary>The host's class.</summary>
    public INamedTypeSymbol Host { get; } = host;

    public HostKind Kind { get; } = kind;

    public Compilation Compilation { get; } = compilation;

    /// <summary>The XML documentation of the referenced assemblies.</summary>
    public IReadOnlyDictionary<string, DocumentationEntry> Documentation { get; } = documentation;

    /// <summary>What the host's name says its operations are about: <c>Rockets</c> of <c>RocketsController</c>.</summary>
    public string Noun { get; } = Naming.HostNoun(host.Name);

    /// <summary>The host's <c>[OperationHost]</c>, if it has one.</summary>
    public AttributeData? Attribute { get; } = host.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.OperationHostAttribute));

    /// <summary>The settings of the <c>[OperationHost]</c>.</summary>
    public Dictionary<string, TypedConstant> Settings => field ??= AttributeSettings.Of(Attribute);

    /// <summary>The host's <c>[Operation&lt;T&gt;]</c>s.</summary>
    public AttributeData[] Entries { get; } = [.. host.GetAttributes().Where(a => a.AttributeClass is { IsGenericType: true } c && c.Is(KnownNames.OperationAttribute))];

    /// <summary>The group the host's operations are served under, which names a gRPC service too.</summary>
    public string Group => Settings.Text("Group") ?? Naming.KebabCase(Noun);

    /// <summary>Whether the project references the package whose <c>[RequireAccessOf&lt;TRequest&gt;]</c> asks a request's access rules at its endpoint.</summary>
    public bool HasEndpointAccess { get; } = compilation.GetTypeByMetadataName(AccessStatements.RequireAccessOf) is { };

    public List<DiagnosticInfo> Diagnostics { get; } = [];

    public void Report(DiagnosticDescriptor problem, LocationInfo? location, params string[] arguments) => Diagnostics.Add(DiagnosticInfo.Create(problem, location, arguments));
}

/// <summary>An operation while it is read: one <c>[Operation&lt;T&gt;]</c> of a host and the request it lists.</summary>
internal sealed class OperationContext(HostContext host, INamedTypeSymbol request, AttributeData entry, LocationInfo location)
{
    public HostContext Host { get; } = host;

    public INamedTypeSymbol Request { get; } = request;

    /// <summary>The operation's name, from its request's.</summary>
    public string Name { get; } = Naming.OperationName(request.Name, request.ContainingType?.Name);

    /// <summary>The settings of the <c>[Operation&lt;T&gt;]</c>, which win over those on the request.</summary>
    public Dictionary<string, TypedConstant> Settings { get; } = AttributeSettings.Of(entry);

    /// <summary>The settings of the <c>[ApiOperation]</c> on the request.</summary>
    public Dictionary<string, TypedConstant> OnRequest { get; } = AttributeSettings.Of(request.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.ApiOperationAttribute)));

    /// <summary>Where the operation is listed.</summary>
    public LocationInfo Location { get; } = location;

    public void Report(DiagnosticDescriptor problem, params string[] arguments) => Host.Report(problem, Location, arguments);
}

/// <summary>Everything that was read of an operation, from which its transport takes what it needs. It holds symbols, so no model keeps it.</summary>
/// <param name="Operation">What was written.</param>
/// <param name="Shared">What all transports read.</param>
/// <param name="WireType">The type the transport carries: the operation's input, or its request.</param>
/// <param name="Authorization">Who may call the operation.</param>
/// <param name="Address">Where it is served over HTTP; null on another transport.</param>
/// <param name="Binding">How the request is made from a call.</param>
/// <param name="Response">What it answers.</param>
/// <param name="Target">The operation the response points at.</param>
/// <param name="Headers">What of the response is sent as headers.</param>
internal sealed record OperationRead(
    OperationContext Operation,
    OperationModel Shared,
    INamedTypeSymbol WireType,
    OperationAuthorization Authorization,
    OperationAddress? Address,
    RequestBinding Binding,
    ResponseTypes Response,
    ResponseTarget Target,
    ResponseHeaders Headers
);
