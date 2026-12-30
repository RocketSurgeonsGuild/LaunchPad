namespace Generators.Hosts.Tests;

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
                                  // The host names the obsolete requests; what is generated for them doesn't warn.
                                  .ExpectCompilerDiagnostics("CS0612", "CS0618")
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

        // The generated code names the obsolete requests on purpose: the application sees no warning it didn't write. The host's own
        // [Operation<T>] names the request too, and warns there as any of the application's code does.
        await result.FinalDiagnostics
                    .Where(d => d.Id is "CS0612" or "CS0618" && d.Location.SourceTree?.FilePath.StartsWith("Rocket.Surgery.LaunchPad.Analyzers", StringComparison.Ordinal) == true)
                    .Select(d => d.ToString())
                    .Should()
                    .BeEmpty();
        await Verify(result).UseParameters(host);
    }

    private const string DatedContracts = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Sample.Contracts
        {
            public sealed record RocketModel(System.Guid Id, string Name);

            public static class GetRocket
            {
                public readonly record struct Request(System.Guid Id) : IRequest<RocketModel>;
            }

            public static class RenameRocket
            {
                [System.Obsolete("Use EditRocket instead.")]
                [Deprecated("2027-01-01", Sunset = "2027-07-01", Link = "https://example.com/rockets/rename")]
                public readonly record struct Request(System.Guid Id, string Name) : IRequest<RocketModel>;
            }
        }
        """;

    private static readonly System.Reflection.Assembly[] Versioning =
        [typeof(Asp.Versioning.ApiVersion).Assembly, typeof(Asp.Versioning.Builder.ApiVersionSet).Assembly];

    // [Deprecated] sends the operation's own Deprecation, Sunset and Link before the handler runs, on a route whose version is in the path and
    // on one whose version is in the query string, and states the dates in the OpenAPI document.
    [Test]
    [Arguments(HostCase.MinimalApi, false)]
    [Arguments(HostCase.MinimalApi, true)]
    [Arguments(HostCase.Controller, false)]
    [Arguments(HostCase.Controller, true)]
    public async Task Should_Send_The_Dates_Of_A_Deprecated_Request(HostCase host, bool versionInQueryString)
    {
        var foundation = typeof(Rocket.Surgery.LaunchPad.Foundation.DeprecatedAttribute).Assembly;
        var contracts = await CompileContracts(Mediator.Keryx, DatedContracts, foundation);
        var builder = host == HostCase.Controller
            ? Controllers(Mediator.Keryx, contracts).AddReferences(typeof(Asp.Versioning.ApiVersioningApplicationModelProvider).Assembly)
            : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(Versioning)
                                  .AddReferences(foundation, typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       [OperationHost(Version = "1.0"{{( versionInQueryString ? ", VersionInQueryString = true" : "" )}})]
                                       [Operation<GetRocket.Request>]
                                       #pragma warning disable CS0618
                                       [Operation<RenameRocket.Request>(Verb = "PUT", Route = "{id}/name")]
                                       #pragma warning restore CS0618
                                       {{( host == HostCase.Controller ? "public partial class RocketsController;" : "public static partial class RocketsEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        await Verify(result).UseParameters(host, versionInQueryString);
    }

    // LPAD1052 and LPAD1053, where the request is declared: [Deprecated] needs [Obsolete], and its dates must be days in order.
    [Test]
    public async Task Should_Report_A_Deprecated_Request_That_Is_Not_Obsolete_Or_Has_Bad_Dates()
    {
        var foundation = typeof(Rocket.Surgery.LaunchPad.Foundation.DeprecatedAttribute).Assembly;
        var contracts = await CompileContracts(Mediator.Keryx, "namespace Sample.Contracts { public sealed record RocketModel(System.Guid Id); }");
        var result = await Server(Mediator.Keryx, contracts)
                          .WithAnalyzer<Rocket.Surgery.LaunchPad.Analyzers.Api.DeprecatedAnalyzer>()
                          .AddReferences(foundation)
                          .AddSources(
                               """
                               #pragma warning disable CS0618, CS0612
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Foundation;
                               using Sample.Contracts;

                               namespace Sample.Server
                               {
                                   // Not obsolete: LPAD1052.
                                   [Deprecated("2027-01-01")]
                                   public sealed record RenameRocket(System.Guid Id) : IRequest<RocketModel>;

                                   // Obsolete through the type it is nested in: no diagnostic.
                                   [System.Obsolete]
                                   public static class RetireRocket
                                   {
                                       [Deprecated("2027-01-01", Sunset = "2027-01-01")]
                                       public sealed record Request(System.Guid Id) : IRequest<RocketModel>;
                                   }

                                   // Not a day: LPAD1053.
                                   [System.Obsolete, Deprecated("January 2027")]
                                   public sealed record ScrubRocket(System.Guid Id) : IRequest<RocketModel>;

                                   // A sunset that isn't a day: LPAD1053.
                                   [System.Obsolete, Deprecated("2027-01-01", Sunset = "2027-13-01")]
                                   public sealed record GroundRocket(System.Guid Id) : IRequest<RocketModel>;

                                   // A sunset before the deprecation: LPAD1053.
                                   [System.Obsolete, Deprecated("2027-07-01", Sunset = "2027-01-01")]
                                   public sealed record StackRocket(System.Guid Id) : IRequest<RocketModel>;
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    // LPAD1054: without Asp.Versioning.Http the HTTP servers send none of a [Deprecated] request's headers.
    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Warn_Of_A_Deprecated_Request_In_A_Host_Without_Asp_Versioning(HostCase host)
    {
        var foundation = typeof(Rocket.Surgery.LaunchPad.Foundation.DeprecatedAttribute).Assembly;
        var contracts = await CompileContracts(Mediator.Keryx, DatedContracts, foundation);
        var builder = host == HostCase.Controller ? Controllers(Mediator.Keryx, contracts) : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(foundation)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       #pragma warning disable CS0618
                                       [Operation<RenameRocket.Request>(Verb = "PUT", Route = "{id}/name")]
                                       #pragma warning restore CS0618
                                       {{( host == HostCase.Controller ? "public partial class RocketsController;" : "public static partial class RocketsEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseParameters(host));
    }
}
