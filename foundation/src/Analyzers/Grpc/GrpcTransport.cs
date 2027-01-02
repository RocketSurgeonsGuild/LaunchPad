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
            InnerMessages = InnerMessages(read),
        };

    // The contracts inside what the operation carries: the types of the members of its request, response, stream items and error cases, and of
    // theirs. protobuf-net gives a message the compatibility level of its own type, never that of the message it is in.
    private static EquatableArray<string> InnerMessages(OperationRead read)
    {
        var carried = new[] { read.WireType, read.Response.Kind == MediatorRequestShape.Void ? null : read.Response.Underlying }
                     .Concat(read.Response.ErrorCases)
                     .OfType<ITypeSymbol>()
                     .ToArray();
        var seen = new HashSet<ITypeSymbol>(carried, SymbolEqualityComparer.Default);
        var inner = new List<string>();
        var next = new Queue<ITypeSymbol>(carried);
        while (next.Count > 0)
        {
            foreach (var member in Members(next.Dequeue()).SelectMany(Inside))
            {
                if (!seen.Add(member)) continue;
                next.Enqueue(member);
                if (IsContract(member)) inner.Add(member.FullyQualified());
            }
        }

        // The deepest first, so each is in the model before a message that has it is.
        inner.Reverse();
        return inner.ToEquatableArray();
    }

    private static IEnumerable<ITypeSymbol> Members(ITypeSymbol type)
    {
        for (var current = type as INamedTypeSymbol; current is { SpecialType: SpecialType.None }; current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member is IPropertySymbol { IsStatic: false, IsIndexer: false } property) yield return property.Type;
                else if (member is IFieldSymbol { IsStatic: false, IsImplicitlyDeclared: false } field) yield return field.Type;
            }
        }
    }

    // The type itself without its nullable annotation, or what an array, a Nullable<T>, a collection or a dictionary holds.
    private static IEnumerable<ITypeSymbol> Inside(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol array => Inside(array.ElementType),
            INamedTypeSymbol { IsGenericType: true } generic when !IsContract(generic) => generic.TypeArguments.SelectMany(Inside),
            INamedTypeSymbol named => [named.WithNullableAnnotation(NullableAnnotation.NotAnnotated)],
            _ => [],
        };

    private static bool IsContract(ITypeSymbol type) =>
        type is INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct, IsAbstract: false }
     && type.GetAttributes().Any(a => a.AttributeClass.Is("System.Runtime.Serialization.DataContractAttribute") || a.AttributeClass.Is("ProtoBuf.ProtoContractAttribute"));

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
