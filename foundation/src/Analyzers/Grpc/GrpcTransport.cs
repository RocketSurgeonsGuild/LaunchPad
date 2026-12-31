using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Grpc;

/// <summary>What a code-first gRPC service needs of its operations: what carries them. Its methods are named after the requests.</summary>
internal sealed class GrpcServiceTransport : Transport<GrpcServiceHost, GrpcServiceOperation>
{
    public static GrpcServiceTransport Instance { get; } = new();

    public override bool Serves(HostKind kind) => kind is HostKind.GrpcService;

    // The group is the name of the service, and with it of the path.
    public override bool CanReadAddress(HostContext host) => AddressReader.CanRead(host, ["Group"]);

    public override bool CanReadAddress(OperationContext operation) => true;

    // protobuf-net needs a contract with ordered members for every user type it carries; primitives are wrapped by the generator. A void operation
    // answers Empty. An error case travels in the case-bin trailer, so one with members needs a contract too.
    public override void CheckTypes(OperationContext operation, INamedTypeSymbol wireType, ResponseTypes response)
    {
        var carried = new[] { wireType, response.Kind == MediatorRequestShape.Void ? null : response.Underlying }
                     .Concat(response.ErrorCases.Where(c => !UnionResults.IsProblemData(c) && !UnionResults.Members(c).IsEmpty))
                     .OfType<ITypeSymbol>()
                     .Distinct<ITypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var type in carried.Where(NeedsContract)) operation.Report(ApiDiagnostics.GrpcSerialization, type.ToDisplayString());
    }

    public override GrpcServiceOperation Operation(OperationRead read) =>
        new(read)
        {
            RequestIsMessage = WireTypes.IsMessage(read.WireType),
            ResponseIsMessage = read.Response.NotNull is { } response && WireTypes.IsMessage(response),
            RequestIsStruct = IsStructMessage(read.WireType),
            ResponseIsStruct = read.Response is { NotNull: { } value, Kind: not MediatorRequestShape.Void } && IsStructMessage(value),
            RequestMessageName = WireTypes.NestedName(read.WireType),
            ResponseMessageName = WireTypes.NestedName(read.Response.NotNull),
        };

    public override GrpcServiceHost Host(HostContext host, HostModel shared, EquatableArray<GrpcServiceOperation> operations) =>
        new(shared, operations)
        {
            Group = host.Group,
            CanExportProto = host.Compilation.GetTypeByMetadataName("ProtoBuf.Grpc.Reflection.SchemaGenerator") is { },
        };

    // A user struct: wrapped in Message<T> for protobuf-net.Grpc, but on the wire as the struct itself (a surrogate).
    private static bool IsStructMessage(ITypeSymbol type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Struct, SpecialType: SpecialType.None, IsGenericType: false } named
     && named.ContainingNamespace?.ToDisplayString() is not "System" && !named.ContainingNamespace!.ToDisplayString().StartsWith("System.", StringComparison.Ordinal);

    private static bool NeedsContract(ITypeSymbol type) =>
        type is INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct } named
     && named.ContainingNamespace?.ToDisplayString() is not ( "System" or "System.Collections.Generic" )
     && !named.GetAttributes().Any(a => a.AttributeClass.Is("System.Runtime.Serialization.DataContractAttribute") || a.AttributeClass.Is("ProtoBuf.ProtoContractAttribute"));
}

/// <summary>What a proto-first gRPC service needs of its operations: the rpc each one implements.</summary>
internal sealed class GrpcProtoTransport : Transport<GrpcProtoHost, GrpcProtoOperation>
{
    public static GrpcProtoTransport Instance { get; } = new();

    public override bool Serves(HostKind kind) => kind is HostKind.GrpcProtoService;

    // The .proto names the service.
    public override bool CanReadAddress(HostContext host) => true;

    // The name of the rpc.
    public override bool CanReadAddress(OperationContext operation) => AddressReader.CanRead(operation, [("Name", "Name")]);

    public override GrpcProtoOperation? Operation(OperationRead read) => ProtoRpcs.Match(read.Operation, read.Shared.Kind) is { } rpc ? new(read) { Rpc = rpc } : null;

    public override GrpcProtoHost Host(HostContext host, HostModel shared, EquatableArray<GrpcProtoOperation> operations) => new(shared, operations);
}
