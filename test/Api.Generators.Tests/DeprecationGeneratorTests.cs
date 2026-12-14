namespace Api.Generators.Tests;

/// <summary>
///     A request marked <c>[Obsolete]</c> deprecates its operation on every transport: <c>deprecated: true</c> and the message in the
///     description of the OpenAPI operation, <c>@deprecated</c> on the GraphQL field and <c>option deprecated = true</c> on the rpc of the
///     exported <c>.proto</c>. The generated servers name the request without the compiler's obsolete warnings.
/// </summary>
public class DeprecationGeneratorTests() : GeneratorTest()
{
    // Data contracts, so the gRPC host has nothing else to report.
    private const string Contracts = """
        #nullable enable
        using System.Runtime.Serialization;
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;

        namespace Sample.Contracts
        {
            [DataContract] public sealed record RocketModel([property: DataMember(Order = 1)] System.Guid Id, [property: DataMember(Order = 2)] string Name);

            public static class GetRocket
            {
                [DataContract] public readonly record struct Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest<RocketModel>;
            }

            public static class RenameRocket
            {
                [System.Obsolete("Use EditRocket instead.")]
                [ApiOperation(Description = "The new name must be unique.")]
                [DataContract]
                public readonly record struct Request([property: DataMember(Order = 1)] System.Guid Id, [property: DataMember(Order = 2)] string Name) : IRequest<RocketModel>;
            }

            public static class RetireRocket
            {
                [System.Obsolete]
                [DataContract]
                public readonly record struct Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest;
            }
        }
        """;

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    [Arguments(HostCase.GraphQLMutation)]
    [Arguments(HostCase.GrpcService)]
    public async Task Should_Deprecate_The_Operation_Of_An_Obsolete_Request(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts, typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var builder = host switch
        {
            HostCase.MinimalApi => Server(Mediator.Keryx, contracts),
            HostCase.Controller => Controllers(Mediator.Keryx, contracts),
            HostCase.GraphQLMutation => GraphQLServer(Mediator.Keryx, contracts),
            HostCase.GrpcService => GrpcServer(Mediator.Keryx, contracts),
            _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
        };
        var hostName = host switch
        {
            HostCase.MinimalApi => "public static partial class RocketsEndpoints;",
            HostCase.Controller => "public partial class RocketsController;",
            HostCase.GraphQLMutation => "public partial class RocketsMutations;",
            HostCase.GrpcService => "public partial class RocketsService;",
            _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
        };
        var http = host is HostCase.MinimalApi or HostCase.Controller;
        var result = await builder.AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       {{( host == HostCase.GraphQLMutation ? "" : "[Operation<GetRocket.Request>]" )}}
                                       [Operation<RenameRocket.Request>{{( http ? "(Verb = \"PUT\", Route = \"{id}/name\")" : "" )}}]
                                       [Operation<RetireRocket.Request>{{( http ? "(Verb = \"DELETE\", Route = \"{id}/retirement\")" : "" )}}]
                                       {{hostName}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        // The generated code names the obsolete requests on purpose: the application sees no warning it didn't write. The host's own
        // [Operation<T>] names the request too, and warns there as any of the application's code does.
        await result.FinalDiagnostics
                    .Where(d => d.Id is "CS0612" or "CS0618" && d.Location.SourceTree?.FilePath.StartsWith("Rocket.Surgery.LaunchPad.Analyzers", StringComparison.Ordinal) == true)
                    .Select(d => d.ToString())
                    .Should()
                    .BeEmpty();
        await Verify(result).UseParameters(host);
    }
}
