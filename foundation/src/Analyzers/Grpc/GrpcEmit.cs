using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Mediators;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Grpc;

/// <summary>
///     The code-first gRPC contract a gRPC service host gets: the service name (the group), the operation names and the message shapes, which is
///     all protobuf-net.Grpc puts on the wire.
/// </summary>
/// <remarks>
///     protobuf-net.Grpc only carries classes. A request, response or stream item that isn't one (a struct request, a <c>bool</c> response) travels
///     in the contract's nested <c>Message&lt;T&gt;</c>, wrapped and unwrapped by the generated service. A user struct is the wrapper's
///     protobuf-net surrogate, so the wire (and the <c>.proto</c>) carries the struct's own message, as it would a class; a primitive stays
///     wrapped (<c>message Message_Boolean { bool Value = 1; }</c>).
/// </remarks>
internal static class GrpcEmit
{
    // In milliseconds. After a minute it is no longer a busy server but a deadlock.
    private const int ModelTimeout = 60_000;

    private const string Failures = "global::Rocket.Surgery.LaunchPad.Validation.ValidationErrors";

    /// <summary>
    ///     What the generated helpers take of an error case after its status, name and message: its detail and, for a case with the failures of a
    ///     request, those: in the detail for a person, and as the JSON of the trailer <c>Validation.Grpc</c> answers a thrown failure with.
    /// </summary>
    public static IEnumerable<CodeExpression> Details(UnionCaseModel error, CodeExpression value)
    {
        var detail = error.DetailMember is { } name ? Member(value, name) : null;
        return error.FailuresMember is not { } failures
            ? detail is { } ? [detail] : []
            : [Invoke(Member(Failures, "Describe"), detail ?? Null, Member(value, failures)), Invoke(Member(Failures, "ToUtf8Json"), Member(value, failures))];
    }

    public static string ContractName(GrpcServiceHost host) => $"I{host.Name}Contract";

    /// <summary>
    ///     The <c>.proto</c> package the service lives in: the group, with what a package can't hold as underscores (launch-records →
    ///     launch_records). Part of the route (<c>/rockets.Rockets/GetRocket</c>), so clients generated from the <c>.proto</c> reach the server
    ///     whatever the server's C# namespace; protobuf-net would otherwise name the package after the namespace but route without it.
    /// </summary>
    public static string PackageName(GrpcServiceHost host) => string.Join(".", host.Group.Split(['/', '.'], StringSplitOptions.RemoveEmptyEntries).Select(part => part.Replace('-', '_')));

    /// <summary>The gRPC service name: the group in PascalCase, e.g. launch-records → LaunchRecords.</summary>
    public static string ServiceName(GrpcServiceHost host) =>
        string.Concat(host.Group.Split(['-', '/', '.'], StringSplitOptions.RemoveEmptyEntries).Select(part => char.ToUpperInvariant(part[0]) + part[1..]));

    public static CodeType Message(GrpcServiceHost host, string type) => Qualified(Id(ContractName(host)), GenericName("Message", Type(type)));

    public static CodeType WireRequest(GrpcServiceHost host, GrpcServiceOperation operation) => operation.RequestIsMessage ? Type(operation.WireType) : Message(host, operation.WireType);

    /// <summary>What carries a response, or one item of a stream, which is null where the request says it can be.</summary>
    public static CodeType WireResponse(GrpcServiceHost host, GrpcServiceOperation operation)
    {
        var type = operation is { Kind: MediatorRequestShape.Stream, Union: null } ? operation.StreamItemType! : operation.ResponseTypeNotNull!;
        return operation.ResponseIsMessage ? Type(type) : Message(host, type);
    }

    /// <summary>A contract method's return type and parameters (<c>request</c>, <c>context</c>).</summary>
    public static (CodeType ReturnType, IReadOnlyList<CodeParameter> Parameters) Signature(GrpcServiceHost host, GrpcServiceOperation operation, bool withDefault)
    {
        var parameters = Parameters(
            Parameter(WireRequest(host, operation), "request"),
            Parameter(Type("global::ProtoBuf.Grpc.CallContext"), "context", defaultValue: withDefault ? Default : null)
        );
        var returnType = operation.Kind switch
        {
            MediatorRequestShape.Stream => AsyncEnumerable(WireResponse(host, operation)),
            MediatorRequestShape.Void => ValueTask(),
            MediatorRequestShape.Unary => ValueTask(WireResponse(host, operation)),
            _ => throw new ArgumentOutOfRangeException(nameof(operation)),
        };
        return (returnType, parameters);
    }

    public static CodeTypeDeclaration Contract(GrpcServiceHost host, IEnumerable<GrpcServiceOperation> operations, Version? version)
    {
        var members = operations.Select(
                                     operation =>
                                     {
                                         var (returnType, parameters) = Signature(host, operation, withDefault: true);
                                         return (CodeMember)ApiSyntax.Signature(returnType, operation.Name, parameters)
                                                                                .AddAttributeLists(Attribute("global::ProtoBuf.Grpc.Configuration.Operation", Arg(Literal(operation.Name))));
                                     }
                                 )
                                .Append(MessageClass());
        return Interface(ContractName(host), Modifiers(Accessibility(host.Accessibility)), members)
              .AddAttributeLists(Attribute("global::ProtoBuf.Grpc.Configuration.Service", Arg(Literal(PackageName(host) + "." + ServiceName(host)))), GeneratedCode("Rocket.Surgery.LaunchPad.Api", version))
              .Summary($"The gRPC contract of <see cref=\"{Identifiers.Escape(host.Name)}\" />: service <c>{PackageName(host)}.{ServiceName(host)}</c>, one operation per listed request.");
    }

    private static CodeTypeDeclaration MessageClass() =>
        Class(
                "Message",
                Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.SealedKeyword),
                [
                    Constructor("Message", Parameters(), []),
                    Constructor("Message", Parameters(Parameter(Id("T"), "value")), [Statement(Assign(Id("Value"), Id("value")))]),
                    AutoProperty(Modifiers(SyntaxKind.PublicKeyword), Id("T"), "Value", NullForgiving(Default))
                       .AddAttributeLists(Attribute("global::System.Runtime.Serialization.DataMember", Arg("Order", Literal(1)))),
                    // What protobuf-net converts through when the carried struct is the surrogate; it converts the (null) existing value too.
                    Conversion(MessageOfT, Id("T"), New(MessageOfT, Id("value"))),
                    Conversion(Id("T"), MessageOfT, Conditional(IsNull(Id("value")), NullForgiving(Default), Member(Id("value"), "Value"))),
                ]
            )
           .WithTypeParameters("T")
           .AddAttributeLists(Attribute("global::System.Runtime.Serialization.DataContract"))
           .Summary("Carries a request, response or stream item that isn't a class, which protobuf-net.Grpc requires.");

    private static readonly CodeType MessageOfT = GenericName("Message", Id("T"));

    private static CodeConversionOperator Conversion(CodeType to, CodeType from, CodeExpression body) =>
        ImplicitConversion(Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword), to, Parameter(from, "value"), body);

    /// <summary>The union error cases the operations send as messages in the <c>case-bin</c> trailer: classes with members, once each.</summary>
    public static IEnumerable<UnionCaseModel> ErrorCaseMessages(IEnumerable<GrpcServiceOperation> operations) =>
        operations.SelectMany(o => o.Union?.Errors.Where(e => e.IsMessage && !e.Members.IsEmpty) ?? []).GroupBy(e => e.Type, StringComparer.Ordinal).Select(g => g.First());

    /// <summary>
    ///     <c>ConfigureGrpcModel()</c> on the host, called by the generated <c>Map{Host}()</c> and <c>GetProto()</c> before protobuf-net builds its
    ///     serializers. Each carried class is added to protobuf-net's model once: at compatibility level 300, so Guids, decimals, DateTimes and
    ///     TimeSpans travel as the standard types a <c>.proto</c> declares rather than protobuf-net's own bcl.proto messages; created without a
    ///     constructor when it has no parameterless one (positional records); and, when nested, named with its container
    ///     (<c>CreateRocketRequest</c>), so the many <c>X.Request</c> types don't all become <c>message Request</c>. A carried struct is then made
    ///     the surrogate of its <c>Message&lt;T&gt;</c>. The contracts inside a carried message are added the same way, with their own names:
    ///     protobuf-net gives a message the level of its own type, so an ID in an item of a list would be a bcl.proto Guid otherwise.
    ///     <para>
    ///         <c>RuntimeTypeModel.Default</c> is process-wide, so every generated host, in whatever assembly, configures it under a lock on that
    ///         instance: protobuf-net locks only on objects of its own, never on the model, so no generated host can deadlock against it. The host
    ///         is marked configured once its types are in, so a second caller waits rather than building serializers from a half-configured model.
    ///     </para>
    ///     <para>
    ///         protobuf-net waits 5 seconds for the model while another thread builds a serializer. After that protobuf-net.Grpc takes the type for one
    ///         that can't be sent, for good, and the service is mapped without the operations that carry it. So a server that is busy when it starts
    ///         gets more time, unless the application has given it more already.
    ///     </para>
    /// </summary>
    public static IEnumerable<CodeMember> ModelConfiguration(GrpcServiceHost host, IReadOnlyList<GrpcServiceOperation> operations)
    {
        // A message inside a message first: it keeps the name protobuf-net gives it.
        var types = operations.SelectMany(static o => o.InnerMessages).Select(static t => (Type: (string?)t, Name: (string?)null)).Concat(operations.SelectMany(
                                   o => new (string? Type, string? Name)[]
                                   {
                                       (o.RequestIsMessage || o.RequestIsStruct ? o.WireType : null, o.RequestMessageName),
                                       (o.ResponseIsMessage || o.ResponseIsStruct ? o.ResponseTypeNotNull : null, o.ResponseMessageName),
                                   }
                               ))
                              // An error case of a union with members travels in the case-bin trailer.
                              .Concat(ErrorCaseMessages(operations).Select(e => (Type: (string?)e.Type, Name: e.NestedName)))
                              .Where(t => t.Type is { })
                              .GroupBy(t => t.Type!, StringComparer.Ordinal)
                              // One that is carried by itself too has the name it has there.
                              .Select(g => (Type: g.Key, Name: g.Select(static t => t.Name).FirstOrDefault(static name => name is { })))
                              .ToArray();
        var structs = operations.SelectMany(o => new[] { o.RequestIsStruct ? o.WireType : null, o.ResponseIsStruct ? o.ResponseTypeNotNull : null })
                                .OfType<string>()
                                .Distinct(StringComparer.Ordinal)
                                .ToArray();
        var model = Member("global::ProtoBuf.Meta.RuntimeTypeModel", "Default");
        yield return Field(Modifiers(SyntaxKind.PrivateKeyword, SyntaxKind.StaticKeyword), BoolType, "__grpcModelConfigured");
        yield return Method(
                Modifiers(SyntaxKind.InternalKeyword, SyntaxKind.StaticKeyword),
                VoidType,
                "ConfigureGrpcModel",
                Parameters(),
                [
                    Lock(
                        model,
                        Block(
                            new[]
                                {
                                    If(Id("__grpcModelConfigured"), Return()),
                                    Statement(Assign(Member(model, "MetadataTimeoutMilliseconds"), Invoke(Member("global::System.Math", "Max"), Member(model, "MetadataTimeoutMilliseconds"), Literal(ModelTimeout)))),
                                }
                               .Concat(types.Select(t => Statement(Invoke(Id("__ConfigureGrpcType"), TypeOf(Type(t.Type)), t.Name is { } name ? Literal(name) : Null))))
                               .Concat(structs.Select(t => Statement(Invoke(Id("__ConfigureGrpcSurrogate"), TypeOf(Message(host, t)), TypeOf(Type(t))))))
                               .Append(Statement(Assign(Id("__grpcModelConfigured"), True)))
                        )
                    ),
                ]
            )
           .Summary("Adds the carried messages to protobuf-net's model: standard types, no constructor for positional records, nested types named with their container, structs on the wire as themselves.");
        var dynamicallyAccessed = Attribute(
            "global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers",
            Arg(Member("global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes", "PublicParameterlessConstructor"))
        );
        yield return Method(
            Modifiers(SyntaxKind.PrivateKeyword, SyntaxKind.StaticKeyword),
            VoidType,
            "__ConfigureGrpcType",
            Parameters(Parameter(Type("global::System.Type"), "type", dynamicallyAccessed), Parameter(Type("string?"), "name")),
            [
                // Called under the model's lock. Another host that carries the same type has configured it already. (IsDefined would add it, at the
                // default level.)
                ForEach(
                    Type("global::ProtoBuf.Meta.MetaType"),
                    "existing",
                    Invoke(Member(model, "GetTypes")),
                    If(Equal(Member(Id("existing"), "Type"), Id("type")), Return())
                ),
                Var("meta", Invoke(Member(model, "Add"), Id("type"), True, Member("global::ProtoBuf.CompatibilityLevel", "Level300"))),
                If(IsNull(Invoke(Member(Id("type"), "GetConstructor"), Member("global::System.Type", "EmptyTypes"))), Statement(Assign(Member(Id("meta"), "UseConstructor"), False))),
                If(NotEqual(Id("name"), Null), Statement(Assign(Member(Id("meta"), "Name"), NullForgiving(Id("name"))))),
            ]
        );
        if (structs.Length == 0) yield break;
        yield return Method(
            Modifiers(SyntaxKind.PrivateKeyword, SyntaxKind.StaticKeyword),
            VoidType,
            "__ConfigureGrpcSurrogate",
            Parameters(Parameter(Type("global::System.Type"), "wrapper"), Parameter(Type("global::System.Type"), "type")),
            [
                ForEach(
                    Type("global::ProtoBuf.Meta.MetaType"),
                    "existing",
                    Invoke(Member(model, "GetTypes")),
                    If(Equal(Member(Id("existing"), "Type"), Id("wrapper")), Return())
                ),
                Statement(Invoke(Member(Invoke(Member(model, "Add"), Id("wrapper"), False), "SetSurrogate"), Id("type"))),
            ]
        );
    }
}
