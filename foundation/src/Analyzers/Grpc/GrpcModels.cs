
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

namespace Rocket.Surgery.LaunchPad.Analyzers.Grpc;

/// <summary>An operation as a code-first gRPC service carries it, with protobuf-net.</summary>
internal sealed record GrpcServiceOperation : EndpointOperation
{
    public GrpcServiceOperation(OperationRead read)
        : base(read) { }

    /// <summary>Whether what carries the request is a class protobuf-net.Grpc takes as a message as it is; anything else travels in the contract's <c>Message&lt;T&gt;</c>.</summary>
    public required bool RequestIsMessage { get; init; }

    /// <summary>The same of the response.</summary>
    public required bool ResponseIsMessage { get; init; }

    /// <summary>Whether it is a struct of the application's, which is on the wire as itself and not as a message with one field.</summary>
    public required bool RequestIsStruct { get; init; }

    /// <summary>The same of the response.</summary>
    public required bool ResponseIsStruct { get; init; }

    /// <summary>The name of the request's message where the type is nested: with its container's in front.</summary>
    public required string? RequestMessageName { get; init; }

    /// <summary>The same of the response.</summary>
    public required string? ResponseMessageName { get; init; }

    /// <summary>The contracts inside the messages the operation carries, which are messages of their own, the deepest first.</summary>
    public required EquatableArray<string> InnerMessages { get; init; }
}

/// <summary>A code-first gRPC service.</summary>
internal sealed record GrpcServiceHost : HostModel<GrpcServiceOperation>
{
    public GrpcServiceHost(HostModel shared, EquatableArray<GrpcServiceOperation> operations)
        : base(shared, operations) { }

    /// <summary>The group that names the service and its package.</summary>
    public required string Group { get; init; }

    /// <summary>Whether the project references protobuf-net.Grpc.Reflection, which <c>GetProto()</c> needs.</summary>
    public required bool CanExportProto { get; init; }
}

/// <summary>An operation as a proto-first gRPC service carries it: the messages are those of its <c>.proto</c>.</summary>
internal sealed record GrpcProtoOperation : EndpointOperation
{
    public GrpcProtoOperation(OperationRead read)
        : base(read) { }

    public required RpcModel Rpc { get; init; }
}

/// <summary>A proto-first gRPC service.</summary>
internal sealed record GrpcProtoHost : HostModel<GrpcProtoOperation>
{
    public GrpcProtoHost(HostModel shared, EquatableArray<GrpcProtoOperation> operations)
        : base(shared, operations) { }
}

/// <summary>
///     The rpc of a proto-first host's Grpc.Tools service base that an operation implements: its method (overridden by the generated host), its
///     proto messages and whether it streams its responses.
/// </summary>
internal sealed record RpcModel(string Method, string RequestMessage, string ResponseMessage, bool ServerStreaming);

/// <summary>
///     A ZeroAlloc.Mapping mapping the user declared: <c>[Map&lt;Source, Destination&gt;]</c> on <c>Mapper</c>, which gets <c>Mapper.Map(Source)</c>,
///     and with <c>InPlace</c> the update-in-place <c>Mapper.Map(Source, Destination)</c> the mapper declares, which sets settable properties.
/// </summary>
internal sealed record MappingModel(string Mapper, string Source, string Destination, bool DestinationIsProtoMessage, bool InPlace);
