namespace Generators.Hosts.Tests;

/// <summary>
///     Work that is accepted and finishes later: a response marked <c>[Starts&lt;T&gt;]</c> answers 202 Accepted over HTTP, with a
///     <c>Location</c> for <c>T</c>'s operation, and its <c>[RetryAfter]</c> member is sent as the <c>Retry-After</c> header.
/// </summary>
public class StartsGeneratorTests() : GeneratorTest()
{
    private const string Contracts = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;

        namespace Sample.Contracts
        {
            public sealed record LaunchStatus(System.Guid Id, bool Done);

            public static class GetLaunchStatus { public sealed record Request(System.Guid Id) : IRequest<LaunchStatus?>; }

            public static class StartLaunch
            {
                public sealed record Request(string Name) : IRequest<Response>;

                [Starts(typeof(GetLaunchStatus.Request))]
                public sealed record Response(System.Guid Id)
                {
                    [RetryAfter] public int? RetryAfter { get; init; }
                }
            }

            public static class StartCountdown
            {
                public sealed record Request(System.Guid Id) : IRequest<Response>;

                [Starts(typeof(GetLaunchStatus.Request))]
                public sealed record Response(System.Guid Id, [property: RetryAfter] System.TimeSpan RetryAfter);
            }
        }
        """;

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Answer_Accepted_With_A_Location(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts);
        var builder = host == HostCase.Controller ? Controllers(Mediator.Keryx, contracts) : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       [Operation<GetLaunchStatus.Request>(Route = "{id}/status")]
                                       [Operation<StartLaunch.Request>]
                                       [Operation<StartCountdown.Request>(Route = "{id}/countdown")]
                                       {{( host == HostCase.Controller ? "public partial class LaunchesController;" : "public static partial class LaunchesEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }

    // gRPC and GraphQL return the response as it is: no status, no headers.
    [Test]
    [Arguments(HostCase.GrpcService)]
    [Arguments(HostCase.GraphQLMutation)]
    public async Task Should_Return_The_Response_As_It_Is(HostCase host)
    {
        var contracts = await CompileContracts(
            Mediator.Keryx,
            """
            #nullable enable
            using System.Runtime.Serialization;
            using Keryx;
            using Rocket.Surgery.LaunchPad.Api;

            namespace Sample.Contracts
            {
                [DataContract] public sealed record LaunchStatus([property: DataMember(Order = 1)] System.Guid Id);

                public static class GetLaunchStatus { [DataContract] public sealed record Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest<LaunchStatus>; }

                public static class StartLaunch
                {
                    [DataContract] public sealed record Request([property: DataMember(Order = 1)] string Name) : IRequest<Response>;

                    [Starts(typeof(GetLaunchStatus.Request)), DataContract]
                    public sealed record Response([property: DataMember(Order = 1)] System.Guid Id, [property: DataMember(Order = 2), RetryAfter] int? RetryAfter);
                }
            }
            """,
            typeof(System.Runtime.Serialization.DataContractAttribute).Assembly
        );
        var result = await ( host == HostCase.GrpcService ? GrpcServer(Mediator.Keryx, contracts) : GraphQLServer(Mediator.Keryx, contracts) )
                          .AddSources(
                               host == HostCase.GrpcService
                                   ? """
                                     using Rocket.Surgery.LaunchPad.Api;
                                     using Sample.Contracts;

                                     [Operation<StartLaunch.Request>]
                                     public partial class LaunchesService;
                                     """
                                   : """
                                     using Rocket.Surgery.LaunchPad.Api;
                                     using Sample.Contracts;

                                     [Operation<StartLaunch.Request>]
                                     public partial class LaunchesMutations;
                                     """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }

    // A Location that can't be built is LPAD1023, as it is for [Creates]; [Starts(typeof(T))] with [Creates] is LPAD1047; a [RetryAfter] that is
    // neither a whole number of seconds nor a TimeSpan is LPAD1048.
    [Test]
    public async Task Should_Report_What_Cannot_Answer_Accepted()
    {
        var contracts = await CompileContracts(
            Mediator.Keryx,
            """
            #nullable enable
            using Keryx;
            using Rocket.Surgery.LaunchPad.Api;

            namespace Sample.Contracts
            {
                public sealed record LaunchStatus(System.Guid Id);

                public static class GetLaunchStatus { public sealed record Request(System.Guid Id) : IRequest<LaunchStatus>; }
                public static class GetUnlistedStatus { public sealed record Request(System.Guid Id) : IRequest<LaunchStatus>; }

                public static class StartLaunch
                {
                    public sealed record Request(string Name) : IRequest<Response>;
                    [Starts(typeof(GetLaunchStatus.Request))] public sealed record Response(string Name);
                }

                public static class StartUnlisted
                {
                    public sealed record Request(string Name) : IRequest<Response>;
                    [Starts(typeof(GetUnlistedStatus.Request))] public sealed record Response(System.Guid Id);
                }

                public static class StartTwice
                {
                    public sealed record Request(string Name) : IRequest<Response>;
                    [Starts(typeof(GetLaunchStatus.Request)), Creates(typeof(GetLaunchStatus.Request))] public sealed record Response(System.Guid Id);
                }

                public static class StartLater
                {
                    public sealed record Request(string Name) : IRequest<Response>;
                    [Starts(typeof(GetLaunchStatus.Request))] public sealed record Response(System.Guid Id, [property: RetryAfter] string RetryAfter);
                }
            }
            """
        );
        var result = await Server(Mediator.Keryx, contracts)
                          .AddSources(
                               """
                               using Rocket.Surgery.LaunchPad.Api;
                               using Sample.Contracts;

                               [Operation<GetLaunchStatus.Request>]
                               [Operation<StartLaunch.Request>]
                               [Operation<StartUnlisted.Request>]
                               [Operation<StartTwice.Request>]
                               [Operation<StartLater.Request>]
                               public static partial class LaunchesEndpoints;
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }
}
