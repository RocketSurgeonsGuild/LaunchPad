using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Idempotency;

namespace Api.Generators.Tests;

/// <summary>
///     Idempotency keys (ADR-0016): a request's <c>[IdempotencyKey]</c> member is read from the <c>Idempotency-Key</c> header over HTTP, and
///     the analyzer writes what the idempotency behavior reads the key through and stores the response with, where the request is declared.
/// </summary>
public class IdempotencyKeyGeneratorTests() : GeneratorTest()
{
    private const string Contracts = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Sample.Contracts
        {
            public sealed record RocketModel(System.Guid Id, string Name);

            [System.Runtime.CompilerServices.Union]
            public readonly struct LaunchRocketResult : System.Runtime.CompilerServices.IUnion
            {
                public LaunchRocketResult(RocketModel value) => Value = value;
                public LaunchRocketResult(NotFound value) => Value = value;
                public LaunchRocketResult(Problem value) => Value = value;
                public object? Value { get; }
            }

            [System.Runtime.CompilerServices.Union]
            public readonly struct CreateRocketResult : System.Runtime.CompilerServices.IUnion
            {
                public CreateRocketResult(RocketModel value) => Value = value;
                public CreateRocketResult(UnprocessableEntity value) => Value = value;
                public CreateRocketResult(Conflict value) => Value = value;
                public object? Value { get; }
            }

            public static class CreateRocket
            {
                public sealed record Request(string Name) : IRequest<CreateRocketResult>
                {
                    [IdempotencyKey] public string? IdempotencyKey { get; init; }
                }
            }

            public static class LaunchRocket
            {
                public sealed record Request(System.Guid Id, [property: IdempotencyKey] string? Key) : IRequest<LaunchRocketResult>;
            }
        }
        """;

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Read_The_Idempotency_Key_Header(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts, typeof(Rocket.Surgery.LaunchPad.Foundation.Problem).Assembly);
        var builder = host == HostCase.Controller ? Controllers(Mediator.Keryx, contracts) : Server(Mediator.Keryx, contracts);
        var result = await builder.AddReferences(typeof(Rocket.Surgery.LaunchPad.Foundation.Problem).Assembly)
                                  .AddSources(
                                       $$"""
                                       using Rocket.Surgery.LaunchPad.Api;
                                       using Sample.Contracts;

                                       [Operation<CreateRocket.Request>]
                                       [Operation<LaunchRocket.Request>(Route = "{id}/launch", Verb = "POST")]
                                       {{( host == HostCase.Controller ? "public partial class RocketsController;" : "public static partial class RocketsEndpoints;" )}}
                                       """
                                   )
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result).UseParameters(host);
    }

    // Where Foundation's joint template is, the analyzer registers what the behavior needs for each request with a key: a request's hash
    // leaves out the key member by its JSON name, and a misused key is answered with the UnprocessableEntity and Conflict cases, or with
    // the Problem case where the union has no such case.
    [Test]
    public async Task Should_Write_What_The_Behavior_Reads_And_Stores_Through()
    {
        var result = await Declaring(
                               """
                               #nullable enable
                               namespace Rocket.Surgery.LaunchPad.Foundation.Generated
                               {
                                   internal sealed class LaunchPadIdempotentRequestsJoint;
                               }

                               namespace Sample.Contracts
                               {
                                   public static class NameRocket
                                   {
                                       public sealed record Request(System.Guid Id, string Name) : Keryx.IRequest<LaunchRocketResult>
                                       {
                                           [Rocket.Surgery.LaunchPad.Api.IdempotencyKey, System.Text.Json.Serialization.JsonPropertyName("key")]
                                           public string? Key { get; init; }
                                       }
                                   }
                               }
                               """
                           )
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result);
    }

    // An idempotency key is the opaque string the caller sends: a member that isn't one is LPAD1049.
    [Test]
    public async Task Should_Report_An_Idempotency_Key_That_Is_Not_A_String()
    {
        var result = await Declaring(
                               """
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;

                               namespace Sample.Contracts
                               {
                                   public static class ScrubLaunch
                                   {
                                       public sealed record Request(System.Guid Id, [property: IdempotencyKey] System.Guid Key) : IRequest<LaunchRocketResult>;
                                   }
                               }
                               """
                           )
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    // A misused key is answered through the response's cases: a response that has neither both UnprocessableEntity and Conflict nor
    // Problem is LPAD1051, as a validated request's response without the case is LPAD1045.
    [Test]
    public async Task Should_Report_A_Response_That_Cannot_Answer_A_Misused_Key()
    {
        var result = await Declaring(
                               """
                               #nullable enable
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;
                               using Rocket.Surgery.LaunchPad.Foundation;

                               namespace Sample.Contracts
                               {
                                   [System.Runtime.CompilerServices.Union]
                                   public readonly struct ScrubLaunchResult : System.Runtime.CompilerServices.IUnion
                                   {
                                       public ScrubLaunchResult(RocketModel value) => Value = value;
                                       public ScrubLaunchResult(UnprocessableEntity value) => Value = value;
                                       public object? Value { get; }
                                   }

                                   public static class ScrubLaunch
                                   {
                                       public sealed record Request(System.Guid Id, [property: IdempotencyKey] string? Key) : IRequest<ScrubLaunchResult>;
                                   }

                                   public static class RenameRocket
                                   {
                                       public sealed record Request(System.Guid Id, [property: IdempotencyKey] string? Key) : IRequest<RocketModel>;
                                   }
                               }
                               """
                           )
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    private GeneratorTestContext Declaring(string source) =>
        GeneratorTestContextBuilder
           .Create()
           .WithLogger(Logger)
           .WithAssemblyLoadContext(AssemblyLoadContext)
           .WithProjectName("Contracts")
           .WithGenerator<IdempotentRequestGenerator>()
           .AddReferences(FrameworkReferences)
           .AddReferences(MediatorAssemblies(Mediator.Keryx))
           .AddReferences(typeof(Rocket.Surgery.LaunchPad.Foundation.Problem).Assembly, typeof(Microsoft.Extensions.DependencyInjection.IServiceCollection).Assembly, typeof(Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions).Assembly)
           .AddSources(AttributeSources, Contracts, source)
           .Build();
}
