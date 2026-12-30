namespace Generators.Hosts.Tests;

/// <summary>
///     Paged responses: an operation that answers Foundation's <c>CursorPage&lt;T&gt;</c> or <c>OffsetPage&lt;T&gt;</c> sends an RFC 8288 <c>Link</c>
///     header over HTTP, which sets the request's After or Page member, and its OpenAPI document lists that header.
/// </summary>
public class PagingGeneratorTests() : GeneratorTest()
{
    // Foundation's page types, declared here so the test needs no reference to Foundation; the generators bind them by metadata name.
    private const string Contracts = """
        #nullable enable
        using System.Collections.Generic;
        using System.Runtime.Serialization;
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Rocket.Surgery.LaunchPad.Foundation
        {
            public interface ICursorPageRequest { string? After { get; } int? Limit { get; } }
            public interface IOffsetPageRequest { int? Page { get; } int? PageSize { get; } }
            [DataContract] public sealed record CursorPage<T>([property: DataMember(Order = 1)] IReadOnlyList<T> Items, [property: DataMember(Order = 2)] string? Next);
            [DataContract] public sealed record OffsetPage<T>([property: DataMember(Order = 1)] IReadOnlyList<T> Items, [property: DataMember(Order = 2)] int Page, [property: DataMember(Order = 3)] int PageSize, [property: DataMember(Order = 4)] long TotalCount);
        }

        namespace Sample.Contracts
        {
            [DataContract] public sealed record RocketModel([property: DataMember(Order = 1)] System.Guid Id, [property: DataMember(Order = 2)] string Name);

            // A GraphQL mutation, since the generators write no queries.
            public static class ListRocketPage
            {
                [ApiOperation(GraphQLOperation = GraphQLOperation.Mutation), DataContract]
                public sealed record Request([property: DataMember(Order = 1)] string? Name, [property: DataMember(Order = 2)] string? After, [property: DataMember(Order = 3)] int? Limit)
                    : IRequest<CursorPage<RocketModel>>, ICursorPageRequest;
            }

            // The page number is read from "p": the link sets the member's query string name.
            public static class ListNumberedRockets
            {
                [DataContract]
                public sealed record Request([property: DataMember(Order = 1), ApiQuery(Name = "p")] int? Page, [property: DataMember(Order = 2)] int? PageSize)
                    : IRequest<OffsetPage<RocketModel>?>, IOffsetPageRequest;
            }
        }
        """;

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Link_The_Pages_Of_A_Paged_Response(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts, typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var builder = host == HostCase.Controller ? Controllers(Mediator.Keryx, contracts) : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       [Operation<ListRocketPage.Request>(Route = "paged")]
                                       [Operation<ListNumberedRockets.Request>(Route = "numbered")]
                                       {{( host == HostCase.Controller ? "public partial class RocketsController;" : "public static partial class RocketsEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }

    // gRPC and GraphQL carry the page as it is.
    [Test]
    [Arguments(HostCase.GrpcService)]
    [Arguments(HostCase.GraphQLMutation)]
    public async Task Should_Carry_The_Page_As_It_Is(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts, typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var result = await ( host == HostCase.GrpcService ? GrpcServer(Mediator.Keryx, contracts) : GraphQLServer(Mediator.Keryx, contracts) )
                          .AddSources(
                               host == HostCase.GrpcService
                                   ? """
                                     using Rocket.Surgery.LaunchPad.Api;
                                     using Sample.Contracts;

                                     [Operation<ListRocketPage.Request>]
                                     public partial class RocketsService;
                                     """
                                   : """
                                     using Rocket.Surgery.LaunchPad.Api;
                                     using Sample.Contracts;

                                     [Operation<ListRocketPage.Request>]
                                     public partial class RocketsMutations;
                                     """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }
}
