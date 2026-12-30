using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;
using Rocket.Surgery.LaunchPad.Analyzers.Mediator;
using Rocket.Surgery.LaunchPad.Mediators;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Grpc;

/// <summary>
///     Implements proto-first gRPC services: a host deriving the service base Grpc.Tools generated from a <c>.proto</c>
///     (<c>partial class RocketsService : Rockets.RocketsBase</c>) gets an override of each listed operation's rpc, which maps the proto request to
///     the operation's request, sends it through the mediator and maps the response back, plus <c>Map{Host}()</c>.
/// </summary>
/// <remarks>
///     The proto messages are mapped with ZeroAlloc.Mapping, through mappings the user declares (<c>[Map&lt;GetRocketRequest, GetRocket.Request&gt;]</c>
///     on a static partial class): a generator can't see another generator's output, so attributes generated here would never get bodies.
/// </remarks>
[Generator]
public sealed class GrpcProtoServiceGenerator : IIncrementalGenerator
{
    private const string Ct = "__cancellationToken";
    private const string Generated = "global::Rocket.Surgery.LaunchPad.Api.Generated.Grpc";

    // A server can have code-first services too, whose generator writes its own copy of the default policy's attribute.
    private const string GeneratedDefaultPolicy = Generated + "Proto";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var readings = HostPipeline.Readings(context, GrpcProtoTransport.Instance);
        var maps = context.SyntaxProvider.ForAttributeWithMetadataName(KnownNames.MapAttribute, IsClass, static (c, _) => Mappings(c, reverse: false)).Collect();
        var reverseMaps = context.SyntaxProvider.ForAttributeWithMetadataName(KnownNames.ReverseMapAttribute, IsClass, static (c, _) => Mappings(c, reverse: true)).Collect();
        var referenced = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName(KnownNames.MapAttribute) is { });
        var mappings = maps.Combine(reverseMaps)
                           .Select(static (pair, _) => Flatten(pair.Left, pair.Right))
                           .WithTrackingName("ProtoMappings");
        context.RegisterSourceOutput(HostPipeline.Hosts(readings).Combine(mappings).Combine(referenced), static (output, input) => Emit(output, input.Left.Left, input.Left.Right, input.Right));
        context.RegisterSourceOutput(readings.Combine(mappings).Combine(referenced), static (output, input) => Report(output, input.Left.Left, input.Left.Right, input.Right));
    }

    private static bool IsClass(SyntaxNode node, CancellationToken _) => node is Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax;

    private static EquatableArray<MappingModel> Flatten(System.Collections.Immutable.ImmutableArray<EquatableArray<MappingModel>> maps, System.Collections.Immutable.ImmutableArray<EquatableArray<MappingModel>> reverseMaps)
    {
        var result = new List<MappingModel>();
        foreach (var mapper in maps)
        {
            foreach (var mapping in mapper) result.Add(mapping);
        }

        foreach (var mapper in reverseMaps)
        {
            foreach (var mapping in mapper) result.Add(mapping);
        }

        return result.ToEquatableArray();
    }

    // [Map<S, D>] gives Map(S) → D; [ReverseMap<S, D>] gives both directions.
    private static EquatableArray<MappingModel> Mappings(GeneratorAttributeSyntaxContext context, bool reverse)
    {
        var mapperType = (INamedTypeSymbol)context.TargetSymbol;
        var mapper = mapperType.FullyQualified();
        var result = new List<MappingModel>();
        foreach (var attribute in context.Attributes)
        {
            if (attribute.AttributeClass is not { TypeArguments: [var source, var destination] }) continue;
            result.Add(new(mapper, source.FullyQualified(), destination.FullyQualified(), IsProtoMessage(destination), DeclaresInPlace(mapperType, source, destination)));
            if (reverse) result.Add(new(mapper, destination.FullyQualified(), source.FullyQualified(), IsProtoMessage(source), DeclaresInPlace(mapperType, destination, source)));
        }

        return result.ToEquatableArray();
    }

    // ZeroAlloc.Mapping's update-in-place form, partial void Map(TSrc src, TDst existingDst): the one that sets settable properties.
    private static bool DeclaresInPlace(INamedTypeSymbol mapper, ITypeSymbol source, ITypeSymbol destination)
    {
        foreach (var member in mapper.GetMembers("Map"))
        {
            if (member is IMethodSymbol { IsStatic: true, ReturnsVoid: true, Parameters: [var from, var to] }
             && SymbolEqualityComparer.Default.Equals(from.Type, source)
             && SymbolEqualityComparer.Default.Equals(to.Type, destination))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsProtoMessage(ITypeSymbol type)
    {
        foreach (var contract in type.AllInterfaces)
        {
            if (contract.Is(KnownNames.ProtobufMessage)) return true;
        }

        return false;
    }

    private static void Emit(SourceProductionContext output, EquatableArray<GrpcProtoHost> hosts, EquatableArray<MappingModel> mappings, bool mappingReferenced)
    {
        if (hosts.IsEmpty) return;
        if (mappingReferenced) output.AddSource("Rocket.Surgery.LaunchPad.Api.Generated.GrpcProtoHelpers.g.cs", GrpcProtoHelpers);
        if (hosts.Any(h => h.Operations.Any(ServerEmit.NeedsDefaultPolicy))) output.AddSource("Rocket.Surgery.LaunchPad.Api.Generated.GrpcProtoDefaultPolicy.g.cs", ServerEmit.DefaultPolicyHelper(GeneratedDefaultPolicy));
        var mappers = ByTypes(mappings);
        foreach (var host in hosts)
        {
            if (host.HasMediator && mappingReferenced) output.AddSource(HintNames.Of(host.FullyQualifiedName, "GrpcProto"), Write(host, mappers));
        }
    }

    private static void Report(SourceProductionContext output, EquatableArray<HostReading<GrpcProtoHost>> hosts, EquatableArray<MappingModel> mappings, bool mappingReferenced)
    {
        var mappers = ByTypes(mappings);
        foreach (var reading in hosts)
        {
            HostDiagnostics.Report(output, reading);
            if (!reading.Host.HasMediator) continue;
            if (!mappingReferenced)
            {
                output.ReportDiagnostic(DiagnosticInfo.Create(ApiDiagnostics.MappingNotReferenced, reading.Location, reading.Host.Name).ToDiagnostic());
                continue;
            }

            foreach (var (operation, location) in reading.Locate(reading.Host.Operations))
            {
                foreach (var (problem, arguments) in MissingMappings(reading.Host, operation, mappers)) output.ReportDiagnostic(DiagnosticInfo.Create(problem, location, arguments).ToDiagnostic());
            }
        }
    }

    // The first mapping of each pair of types, in the order they were found.
    private static Dictionary<(string Source, string Destination), MappingModel> ByTypes(EquatableArray<MappingModel> mappings)
    {
        var mappers = new Dictionary<(string Source, string Destination), MappingModel>();
        foreach (var mapping in mappings)
        {
            if (!mappers.ContainsKey((mapping.Source, mapping.Destination))) mappers.Add((mapping.Source, mapping.Destination), mapping);
        }

        return mappers;
    }

    // What is missing of the mappings an operation needs, declared by the user: the proto request to the request (or its input type), and the
    // response (the union's value case) to the proto response. A void operation answers an empty proto response. An error case mapped to a
    // proto message travels in the case-bin trailer, so its mapping is checked the same way.
    private static IEnumerable<(DiagnosticDescriptor Problem, string[] Arguments)> MissingMappings(
        GrpcProtoHost host,
        GrpcProtoOperation operation,
        Dictionary<(string Source, string Destination), MappingModel> mappers
    )
    {
        var rpc = operation.Rpc;
        var needed = new List<(string Source, string Destination)> { (rpc.RequestMessage, operation.WireType) };
        if (operation.Kind != MediatorRequestShape.Void) needed.Add((operation.ResponseTypeNotNull!, rpc.ResponseMessage));
        foreach (var (source, destination) in needed)
        {
            if (!mappers.TryGetValue((source, destination), out var mapping))
            {
                yield return (ApiDiagnostics.MappingNotDeclared, [operation.Name, host.Name, Display(source), Display(destination)]);
            }
            else if (IsEmpty(mapping))
            {
                yield return NotInPlace(mapping);
            }
        }

        foreach (var error in operation.Union?.Errors ?? EquatableArray<UnionCaseModel>.Empty)
        {
            if (FindProtoMessage(mappers, error.Type) is { } mapping && IsEmpty(mapping)) yield return NotInPlace(mapping);
        }

        // A proto message is filled in place: ZeroAlloc.Mapping's constructor form would leave it empty.
        static bool IsEmpty(MappingModel mapping) => mapping is { InPlace: false, DestinationIsProtoMessage: true };

        static (DiagnosticDescriptor, string[]) NotInPlace(MappingModel mapping) =>
            (ApiDiagnostics.MappingNotInPlace, [Display(mapping.Mapper), Display(mapping.Source), Display(mapping.Destination)]);

        static string Display(string type) => type.Replace("global::", "");
    }

    private static string Write(GrpcProtoHost host, Dictionary<(string Source, string Destination), MappingModel> mappers)
    {
        var methods = new List<CodeMember>();
        foreach (var operation in host.Operations)
        {
            // Grpc.AspNetCore puts the attributes of the rpc's override on its endpoint.
            if (!MissingMappings(host, operation, mappers).Any()) methods.Add(Operation(operation, mappers).WithAttributeLists(ServerEmit.AuthorizationAttributes(operation, GeneratedDefaultPolicy)));
        }

        var version = typeof(GrpcProtoServiceGenerator).Assembly.GetName().Version;
        var implementation = Class(host.Name, Modifiers(Accessibility(host.Accessibility), SyntaxKind.PartialKeyword), methods)
           .AddAttributeLists(GeneratedCode("Rocket.Surgery.LaunchPad.Api.Grpc", version));
        var map = Method(
                Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword),
                Type("global::Microsoft.AspNetCore.Builder.GrpcServiceEndpointConventionBuilder"),
                $"Map{host.Name}",
                Parameters(This(Type("global::Microsoft.AspNetCore.Routing.IEndpointRouteBuilder"), "endpoints")),
                [Return(Invoke(GenericMember(Name("global::Microsoft.AspNetCore.Builder.GrpcEndpointRouteBuilderExtensions"), "MapGrpcService", Id(host.Name)), Id("endpoints")))]
            )
           .Summary($"Maps <see cref=\"{Identifiers.Escape(host.Name)}\" />. Register gRPC with <c>services.AddGrpc()</c>.");
        var extensions = Class($"{host.Name}EndpointRouteBuilderExtensions", Modifiers(Accessibility(host.Accessibility), SyntaxKind.StaticKeyword), [map])
           .AddAttributeLists(GeneratedCode("Rocket.Surgery.LaunchPad.Api.Grpc", version));
        return Render(host.Namespace, [implementation, extensions]).AllowObsolete(host);
    }

    // One whose mappings are all there.
    private static CodeMethod Operation(GrpcProtoOperation operation, Dictionary<(string Source, string Destination), MappingModel> mappers)
    {
        var rpc = operation.Rpc;
        CodeExpression Call(MappingModel mapping, CodeExpression value) => mapping.InPlace
            ? Invoke(Member($"{Generated}.ApiGrpcProtoMapping", "Into"), value, New(Type(mapping.Destination)), Member(mapping.Mapper, "Map"))
            : Invoke(Member(mapping.Mapper, "Map"), value);
        var mappedRequest = Call(mappers[(rpc.RequestMessage, operation.WireType)], Id("request"));
        CodeExpression Response(CodeExpression? value) =>
            value is null ? New(Type(rpc.ResponseMessage)) : Call(mappers[(operation.ResponseTypeNotNull!, rpc.ResponseMessage)], value);

        var send = ServerDispatch.Send(operation, Ct);
        var body = new List<CodeStatement>
        {
            Var(
                ServerDispatch.SenderParameter,
                GetRequiredService(Type(ServerDispatch.SenderType), Member(Invoke(Member("global::Grpc.Core.ServerCallContextExtensions", "GetHttpContext"), Id("context")), "RequestServices"))
            ),
            Var(Ct, Member(Id("context"), "CancellationToken")),
            Var("__request", operation.InputType is { } ? Invoke(Member(mappedRequest, "Create")) : mappedRequest),
        };
        var notFound = Throw(
            New(
                Type("global::Grpc.Core.RpcException"),
                New(Type("global::Grpc.Core.Status"), Member("global::Grpc.Core.StatusCode", "NotFound"), Literal(operation.Name + " found nothing"))
            )
        );
        CodeStatement Write(CodeExpression value) => Statement(Await(Invoke(Member(Id("responseStream"), "WriteAsync"), Response(value))));

        // A union: the value case answers as usual, each error case is the case's status with its name in the case trailer and, when the user
        // maps the case to a proto message, that message in the case-bin trailer.
        CodeStatement[] Error(UnionCaseModel error, CodeExpression value)
        {
            var message = FindProtoMessage(mappers, error.Type) is { } mapping ? Call(mapping, value) : Null;
            return
            [
                Throw(
                    Invoke(
                        Member($"{Generated}.ApiGrpcProtoErrors", "Error"),
                        new[] { Member("global::Grpc.Core.StatusCode", error.GrpcStatus), Literal(error.Name), message }
                           .Concat(GrpcEmit.Details(error, value))
                    )
                ),
            ];
        }

        if (rpc.ServerStreaming)
        {
            var item = operation.Union is { }
                ? Block(ServerEmit.UnionResult(operation, value => [Write(value!), Continue], Error, null, "__item"))
                : Block(Write(Id("__item")));
            body.Add(AwaitForEach("__item", send, Id(Ct), item));
        }
        else if (operation.Union is { })
        {
            body.Add(Var("__response", Await(send)));
            body.AddRange(ServerEmit.UnionResult(operation, value => [Return(Response(value))], Error, operation.ResponseNullable ? () => [notFound] : null));
        }
        else if (operation.Kind == MediatorRequestShape.Void)
        {
            body.Add(Statement(Await(send)));
            body.Add(Return(Response(null)));
        }
        else
        {
            body.Add(Var("__response", Await(send)));
            if (operation.ResponseNullable) body.Add(If(IsNull(Id("__response")), notFound));
            body.Add(Return(Response(operation.ResponseIsNullableValueType ? Member(Id("__response"), "Value") : Id("__response"))));
        }

        var parameters = rpc.ServerStreaming
            ? Parameters(
                Parameter(Type(rpc.RequestMessage), "request"),
                Parameter(Generic("global::Grpc.Core.IServerStreamWriter", Type(rpc.ResponseMessage)), "responseStream"),
                Parameter(Type("global::Grpc.Core.ServerCallContext"), "context")
            )
            : Parameters(Parameter(Type(rpc.RequestMessage), "request"), Parameter(Type("global::Grpc.Core.ServerCallContext"), "context"));
        return Method(
                Modifiers(SyntaxKind.PublicKeyword, SyntaxKind.OverrideKeyword, SyntaxKind.AsyncKeyword),
                rpc.ServerStreaming ? Task() : Task(Type(rpc.ResponseMessage)),
                rpc.Method,
                parameters,
                body
            )
           .Summary($"Sends <see cref=\"{Cref(operation.RequestType)}\" /> through the mediator.");
    }

    // The proto message the user maps an error case to, if any: its case-bin trailer.
    private static MappingModel? FindProtoMessage(Dictionary<(string Source, string Destination), MappingModel> mappers, string source)
    {
        foreach (var mapping in mappers.Values)
        {
            if (mapping.DestinationIsProtoMessage && string.Equals(mapping.Source, source, StringComparison.Ordinal)) return mapping;
        }

        return null;
    }

    private const string GrpcProtoHelpers = """
// <auto-generated/>
#nullable enable
#pragma warning disable
namespace Rocket.Surgery.LaunchPad.Api.Generated.Grpc
{
    /// <summary>
    ///     Answers an error case of a union response on a proto-first service: an RpcException with the case's status, its name in the <c>case</c>
    ///     trailer and, when the case is mapped to a proto message, that message in the <c>case-bin</c> trailer. The failures of a
    ///     request that is not valid are JSON in the <c>validation-failures-bin</c> trailer.
    /// </summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal static class ApiGrpcProtoErrors
    {
        public static global::Grpc.Core.RpcException Error(global::Grpc.Core.StatusCode status, string caseName, global::Google.Protobuf.IMessage? message, string? detail = null, byte[]? failures = null)
        {
            var trailers = new global::Grpc.Core.Metadata { { "case", caseName } };
            if (message is not null) trailers.Add("case-bin", global::Google.Protobuf.MessageExtensions.ToByteArray(message));
            if (failures is not null) trailers.Add("validation-failures-bin", failures);
            return new global::Grpc.Core.RpcException(new global::Grpc.Core.Status(status, detail ?? caseName), trailers, detail ?? caseName);
        }
    }

    /// <summary>Fills a new proto message through ZeroAlloc.Mapping's update-in-place form: proto messages have settable properties, no constructor parameters.</summary>
    [global::Microsoft.CodeAnalysis.EmbeddedAttribute]
    internal static class ApiGrpcProtoMapping
    {
        public static TDestination Into<TSource, TDestination>(TSource source, TDestination destination, global::System.Action<TSource, TDestination> map)
        {
            map(source, destination);
            return destination;
        }
    }
}
""";
}
