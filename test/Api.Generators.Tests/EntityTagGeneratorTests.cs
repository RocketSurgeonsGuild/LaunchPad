namespace Api.Generators.Tests;

/// <summary>
///     Optimistic concurrency over HTTP: a response's <c>[ETag]</c> member is sent as the <c>ETag</c> header, a request's <c>[IfMatch]</c>
///     member is read from the <c>If-Match</c> header, and a <c>PreconditionFailed</c> case answers 412.
/// </summary>
public class EntityTagGeneratorTests() : GeneratorTest()
{
    private const string Contracts = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;

        namespace Sample.Contracts
        {
            public sealed record RocketModel(System.Guid Id, string Name)
            {
                [ETag] public string? Version { get; init; }
            }

            public sealed record RocketNotFound(System.Guid Id);
            public sealed record PreconditionFailed;

            [System.Runtime.CompilerServices.Union]
            public readonly struct EditRocketResult : System.Runtime.CompilerServices.IUnion
            {
                public EditRocketResult(RocketModel value) => Value = value;
                public EditRocketResult(RocketNotFound value) => Value = value;
                public EditRocketResult(PreconditionFailed value) => Value = value;
                public object? Value { get; }
            }

            public static class GetRocket { public sealed record Request(System.Guid Id) : IRequest<RocketModel?>; }

            public static class CreateRocket { public sealed record Request(string Name) : IRequest<RocketModel>; }

            public static class EditRocket
            {
                public sealed record Request(System.Guid Id, string Name) : IRequest<EditRocketResult>
                {
                    [IfMatch] public string? IfMatch { get; init; }
                }
            }

            public static class DeleteRocket
            {
                public sealed record Request(System.Guid Id, [property: IfMatch] string IfMatch) : IRequest;
            }
        }
        """;

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Send_And_Read_Entity_Tags(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts);
        var builder = host == HostCase.Controller ? Controllers(Mediator.Keryx, contracts) : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       [Operation<GetRocket.Request>]
                                       [Operation<CreateRocket.Request>]
                                       [Operation<EditRocket.Request>]
                                       [Operation<DeleteRocket.Request>]
                                       {{( host == HostCase.Controller ? "public partial class RocketsController;" : "public static partial class RocketsEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }

    // An entity tag is opaque: a member that isn't a string is LPAD1046, on the request and on the response.
    [Test]
    public async Task Should_Report_An_Entity_Tag_That_Is_Not_A_String()
    {
        var contracts = await CompileContracts(
            Mediator.Keryx,
            """
            #nullable enable
            using Keryx;
            using Rocket.Surgery.LaunchPad.Api;

            namespace Sample.Contracts
            {
                public sealed record RocketModel(System.Guid Id, [property: ETag] int Version);

                public static class GetRocket { public sealed record Request(System.Guid Id) : IRequest<RocketModel>; }

                public static class DeleteRocket
                {
                    public sealed record Request(System.Guid Id, [property: IfMatch] int Version) : IRequest;
                }
            }
            """
        );
        var result = await Server(Mediator.Keryx, contracts)
                          .AddSources(
                               """
                               using Rocket.Surgery.LaunchPad.Api;
                               using Sample.Contracts;

                               [Operation<GetRocket.Request>]
                               [Operation<DeleteRocket.Request>]
                               public static partial class RocketsEndpoints;
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }
}
