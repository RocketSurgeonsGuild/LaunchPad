using Rocket.Surgery.LaunchPad.Analyzers.Mediator;

namespace Generators.Core.Tests;

/// <summary>
///     Idempotency keys (ADR-0016): the key of a request that implements <c>IIdempotent</c> is read from the <c>Idempotency-Key</c> header over HTTP, and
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
                public LaunchRocketResult(UnprocessableEntity value) => Value = value;
                public LaunchRocketResult(Conflict value) => Value = value;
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
                public sealed record Request(string Name) : IRequest<CreateRocketResult>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent
                {
                    public Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey { get; init; }
                }
            }

            public static class LaunchRocket
            {
                public sealed record Request(System.Guid Id, Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey) : IRequest<LaunchRocketResult>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent;
            }
        }
        """;

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Read_The_Idempotency_Key_Header(HostCase host)
    {
        var contracts = await CompileContracts(Contracts, typeof(Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData).Assembly);
        var builder = host == HostCase.Controller ? Controllers(contracts) : Server(contracts);
        var result = await builder.AddReferences(typeof(Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData).Assembly)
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

        await Verify(result).UseParameters(host);
    }

    // Where Foundation's joint template is, the analyzer registers what the behavior needs for each request with a key: a request's hash
    // leaves out the key member by its JSON name, and a misused key is answered with the UnprocessableEntity and Conflict cases, or with
    // nothing where the union has no such case (LPAD1051).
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
                                       public sealed record Request(System.Guid Id, string Name) : Keryx.IRequest<LaunchRocketResult>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent
                                       {
                                           [System.Text.Json.Serialization.JsonPropertyName("key")]
                                           public Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey { get; init; }
                                       }
                                   }
                               }
                               """
                           )
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // A partial request that implements IIdempotent and declares no key gets the property, which the hash then leaves out by its name as the
    // application's naming policy writes it.
    [Test]
    public async Task Should_Write_The_Key_Of_A_Partial_Request_That_Declares_None()
    {
        var result = await Declaring(
                               """
                               #nullable enable
                               using Rocket.Surgery.LaunchPad.Foundation;

                               namespace Rocket.Surgery.LaunchPad.Foundation.Generated
                               {
                                   internal sealed class LaunchPadIdempotentRequestsJoint;
                               }

                               namespace Sample.Keys
                               {
                                   public sealed record Named(string Name);

                                   public union Result(Named, UnprocessableEntity, Conflict);

                                   public static partial class NameRocket
                                   {
                                       public sealed partial record Request(System.Guid Id, string Name) : Keryx.IRequest<Result>, IIdempotent;
                                   }

                                   public sealed partial class RenameRocket : Keryx.IRequest<Result>, IIdempotent
                                   {
                                       public static IdempotencyKey? Of(RenameRocket request) => request.IdempotencyKey;
                                   }
                               }
                               """,
                               false
                           )
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // A refusal may turn out otherwise for the same caller later: a case that answers 401 or 403, by its name or its [ApiError], is
    // written as nothing and never read back, and any other error case still is.
    [Test]
    public async Task Should_Not_Store_A_Case_That_Refuses_The_Caller()
    {
        var result = await Declaring(
                               """
                               #nullable enable
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;
                               using Rocket.Surgery.LaunchPad.Foundation;

                               namespace Rocket.Surgery.LaunchPad.Foundation.Generated
                               {
                                   internal sealed class LaunchPadIdempotentRequestsJoint;
                               }

                               namespace Sample.Contracts
                               {
                                   public record RocketError(string Rocket);

                                   [ApiError(403)]
                                   public sealed record NotYourRocket(string Rocket) : RocketError(Rocket);

                                   [ApiError(404)]
                                   public sealed record NoSuchRocket(string Rocket) : RocketError(Rocket);

                                   [System.Runtime.CompilerServices.Union]
                                   public readonly struct BoardRocketResult : System.Runtime.CompilerServices.IUnion
                                   {
                                       public BoardRocketResult(RocketModel value) => Value = value;
                                       public BoardRocketResult(RocketError value) => Value = value;
                                       public BoardRocketResult(NotYourRocket value) => Value = value;
                                       public BoardRocketResult(NoSuchRocket value) => Value = value;
                                       public BoardRocketResult(Unauthorized value) => Value = value;
                                       public BoardRocketResult(Forbidden value) => Value = value;
                                       public BoardRocketResult(UnprocessableEntity value) => Value = value;
                                       public BoardRocketResult(Conflict value) => Value = value;
                                       public object? Value { get; }
                                   }

                                   public static class BoardRocket
                                   {
                                       public sealed record Request(System.Guid Id, Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey) : IRequest<BoardRocketResult>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent;
                                   }
                               }
                               """
                           )
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // The value of a response is what the handler did, whatever its name looks like: run again, it would be done twice.
    [Test]
    [Arguments("ForbiddenZone", true)]
    [Arguments("Forbidden", false)]
    public async Task Should_Store_A_Value_Whose_Name_Looks_Like_A_Refusal(string first, bool stored)
    {
        var result = await Declaring(
                               $$"""
                               #nullable enable
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;
                               using Rocket.Surgery.LaunchPad.Foundation;

                               namespace Rocket.Surgery.LaunchPad.Foundation.Generated
                               {
                                   internal sealed class LaunchPadIdempotentRequestsJoint;
                               }

                               namespace Sample.Contracts
                               {
                                   public sealed record ForbiddenZone(string Name);

                                   [System.Runtime.CompilerServices.Union]
                                   public readonly struct CloseZoneResult : System.Runtime.CompilerServices.IUnion
                                   {
                                       public CloseZoneResult({{first}} value) => Value = value;
                                       public CloseZoneResult(Unauthorized value) => Value = value;
                                       public CloseZoneResult(UnprocessableEntity value) => Value = value;
                                       public CloseZoneResult(Conflict value) => Value = value;
                                       public object? Value { get; }
                                   }

                                   public static class CloseZone
                                   {
                                       public sealed record Request(string Name, Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey) : IRequest<CloseZoneResult>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent;
                                   }
                               }
                               """
                           )
                          .GenerateAsync(TestContext.CancellationToken);

        var generated = result.FinalCompilation.SyntaxTrees.Single(t => t.FilePath.EndsWith("LaunchPadIdempotentRequests.g.cs", StringComparison.Ordinal)).ToString();
        await generated.Contains($"{first} => null,", StringComparison.Ordinal).Should().BeEqualTo(!stored);
        await generated.Should().Contain("Unauthorized => null,");
    }

    // The servers fill the key, and the hash leaves it out of the request's JSON: one that is no public property that can be set is LPAD1049.
    [Test]
    public async Task Should_Report_An_Idempotency_Key_That_Is_Not_A_Public_Property()
    {
        var result = await Declaring(
                               """
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;

                               namespace Sample.Contracts
                               {
                                   public static class ScrubLaunch
                                   {
                                       public sealed record Request(System.Guid Id) : IRequest<LaunchRocketResult>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent
                                       {
                                           Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? Rocket.Surgery.LaunchPad.Foundation.IIdempotent.IdempotencyKey => null;
                                       }
                                   }
                               }
                               """
                           )
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    // A misused key is answered through the response's cases: a response that doesn't have both UnprocessableEntity and Conflict
    // is LPAD1051, as a validated request's response without the case is LPAD1045.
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
                                       public sealed record Request(System.Guid Id, Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey) : IRequest<ScrubLaunchResult>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent;
                                   }

                                   public static class RenameRocket
                                   {
                                       public sealed record Request(System.Guid Id, Rocket.Surgery.LaunchPad.Foundation.IdempotencyKey? IdempotencyKey) : IRequest<RocketModel>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent;
                                   }
                               }
                               """
                           )
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    private TestProject Declaring(string source, bool withContracts = true) =>
        TestProjectBuilder
           .Create("Contracts")
           .WithGenerator<IdempotentRequestGenerator>()
           .AddReferences([.. ReferenceAssemblies.AspNetCore])
           .AddReferences(MediatorAssemblies)
           .AddReferences(typeof(Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData).Assembly, typeof(Microsoft.Extensions.DependencyInjection.IServiceCollection).Assembly, typeof(Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions).Assembly)
           .AddSources(withContracts ? [AttributeSources, Contracts, source] : [AttributeSources, source])
           .Build();
}
