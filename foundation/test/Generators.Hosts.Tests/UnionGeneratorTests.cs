using Microsoft.CodeAnalysis.CSharp;

namespace Generators.Hosts.Tests;

/// <summary>
///     Union responses on every transport: the value case answers as a plain response would, each error case
///     in the transport's error shape with the status its name or <c>[ApiError]</c> gives it.
/// </summary>
public class UnionGeneratorTests() : GeneratorTest()
{
    public static IEnumerable<HostCase> Cases() => Enum.GetValues<HostCase>();

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Answer_Union_Cases(HostCase host)
    {
        var contracts = await CompileContracts(UnionContracts.For(), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var builder = host switch
        {
            HostCase.MinimalApi => Server(contracts),
            HostCase.Controller => Controllers(contracts),
            HostCase.GrpcService => GrpcServer(contracts),
            HostCase.GraphQLMutation => GraphQLServer(contracts),
            _ => throw new ArgumentOutOfRangeException(nameof(host)),
        };
        var result = await builder.AddSources(UnionContracts.Host(host)).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result).UseParameters(host);
    }

    // Every name rule and the endings a name may carry: the generated Minimal API endpoint shows the status each case answers.
    [Test]
    public async Task Should_Map_Case_Names()
    {
        var contracts = await CompileContracts(
            $$"""
            #nullable enable
            using Keryx;

            namespace Sample.Contracts
            {
                public sealed record RocketModel(System.Guid Id);
                public sealed record NotFound;
                public sealed record RocketNotFoundError(System.Guid Id);
                public sealed record InvalidName(string Name);
                public sealed record ValidationProblem(string[] Errors);
                public sealed record Unauthorized;
                public sealed record Unauthenticated;
                public sealed record ForbiddenException;
                public sealed record NameConflictFailure(string Name);

                [System.Runtime.CompilerServices.Union]
                public readonly struct Result : System.Runtime.CompilerServices.IUnion
                {
                    public Result(RocketModel value) => Value = value;
                    public Result(NotFound value) => Value = value;
                    public Result(RocketNotFoundError value) => Value = value;
                    public Result(InvalidName value) => Value = value;
                    public Result(ValidationProblem value) => Value = value;
                    public Result(Unauthorized value) => Value = value;
                    public Result(Unauthenticated value) => Value = value;
                    public Result(ForbiddenException value) => Value = value;
                    public Result(NameConflictFailure value) => Value = value;
                    public object? Value { get; }
                }

                public static class GetRocket { public sealed record Request(System.Guid Id) : IRequest<Result>; }
            }
            """
        );
        var result = await Server(contracts)
                          .AddSources("using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts;\n[Operation<GetRocket.Request>]\npublic static partial class RocketsEndpoints;")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // A native union declared in the server's own project. In source, the compiler declares its case constructors implicitly, unlike those of
    // a union read from a contracts assembly or a hand-written one.
    [Test]
    public async Task Should_Answer_A_Native_Union_Declared_In_The_Server()
    {
        var contracts = await CompileContracts("namespace Sample.Contracts { public sealed record Placeholder; }");
        var result = await Server(contracts)
                          .WithLanguageVersion(LanguageVersion.Preview)
                          .AddSources(
                               """
                               #nullable enable
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;

                               namespace Sample.Server
                               {
                                   public sealed record RocketModel(System.Guid Id);
                                   public sealed record RocketNotFound(System.Guid Id);
                                   public union GetRocketResult(RocketModel, RocketNotFound);

                                   public static class GetRocket { public sealed record Request(System.Guid Id) : IRequest<GetRocketResult>; }

                                   [Operation<GetRocket.Request>]
                                   public static partial class RocketsEndpoints;
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // A union whose value case is nullable answers 404 for null, as a nullable response does.
    [Test]
    public async Task Should_Answer_Not_Found_For_A_Null_Value_Case()
    {
        var contracts = await CompileContracts(
            $$"""
            #nullable enable
            using Keryx;

            namespace Sample.Contracts
            {
                public sealed record RocketModel(System.Guid Id);
                public sealed record Forbidden;

                [System.Runtime.CompilerServices.Union]
                public readonly struct Result : System.Runtime.CompilerServices.IUnion
                {
                    public Result(RocketModel? value) => Value = value;
                    public Result(Forbidden value) => Value = value;
                    public object? Value { get; }
                }

                public static class GetRocket { public sealed record Request(System.Guid Id) : IRequest<Result>; }

                // The union itself is nullable: null answers 404 too.
                public static class FindRocket { public sealed record Request(System.Guid Id) : IRequest<Result?>; }
            }
            """
        );
        var result = await Server(contracts)
                          .AddSources("using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts;\n[Operation<GetRocket.Request>]\n[Operation<FindRocket.Request>(Route = \"find/{id}\")]\npublic static partial class RocketsEndpoints;")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // A native `union` declaration in another assembly: Roslyn doesn't surface its [Union], so the generators find it through IUnion.
    [Test]
    public async Task Should_Answer_A_Native_Union_From_Another_Assembly()
    {
        var contracts = await CompileContracts(
            $$"""
            #nullable enable
            using Keryx;

            namespace Sample.Contracts
            {
                public sealed record RocketModel(System.Guid Id);
                public sealed record NotFound(System.Guid Id);
                public union GetRocketResult(RocketModel, NotFound);
                public static class GetRocket { public sealed record Request(System.Guid Id) : IRequest<GetRocketResult>; }
            }
            """
        );
        var result = await Server(contracts)
                          .AddSources("using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts;\n[Operation<GetRocket.Request>]\npublic static partial class RocketsEndpoints;")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // LaunchPad's standard problem cases, stood in for by name: every case carries its problem data (detail, title, type, instance, properties) in the transport's error shape.
    public const string Problems = """
        namespace Rocket.Surgery.LaunchPad.Foundation
        {
            public interface IProblemDetailsData
            {
                System.Collections.Generic.IDictionary<string, object?> Properties { get; }
                string? Title { get; }
                string? Link { get; }
                string? Instance { get; }
            }

            public sealed record ValidationError(string Code, string Message)
            {
                public System.Collections.Generic.IReadOnlyDictionary<string, string> Arguments { get; init; } = new System.Collections.Generic.Dictionary<string, string>();
            }

            public sealed record NotFound(string? Detail = null) : IProblemDetailsData
            {
                public string? Title { get; init; }
                public string? Link { get; init; }
                public string? Instance { get; init; }
                public System.Collections.Generic.IDictionary<string, object?> Properties { get; init; } = new System.Collections.Generic.Dictionary<string, object?>();
            }
            public sealed record Invalid(string? Detail = null) : IProblemDetailsData
            {
                public string? Title { get; init; }
                public string? Link { get; init; }
                public string? Instance { get; init; }
                public System.Collections.Generic.IDictionary<string, object?> Properties { get; init; } = new System.Collections.Generic.Dictionary<string, object?>();
                public System.Collections.Generic.IReadOnlyDictionary<string, ValidationError[]> Errors { get; init; } = new System.Collections.Generic.Dictionary<string, ValidationError[]>();
            }
            public sealed record UnprocessableEntity(string? Detail = null) : IProblemDetailsData
            {
                public string? Title { get; init; }
                public string? Link { get; init; }
                public string? Instance { get; init; }
                public System.Collections.Generic.IDictionary<string, object?> Properties { get; init; } = new System.Collections.Generic.Dictionary<string, object?>();
                public System.Collections.Generic.IReadOnlyDictionary<string, ValidationError[]> Errors { get; init; } = new System.Collections.Generic.Dictionary<string, ValidationError[]>();
            }
            public sealed record Unauthorized(string? Detail = null) : IProblemDetailsData
            {
                public string? Title { get; init; }
                public string? Link { get; init; }
                public string? Instance { get; init; }
                public System.Collections.Generic.IDictionary<string, object?> Properties { get; init; } = new System.Collections.Generic.Dictionary<string, object?>();
            }
            public sealed record Forbidden(string? Detail = null) : IProblemDetailsData
            {
                public string? Title { get; init; }
                public string? Link { get; init; }
                public string? Instance { get; init; }
                public System.Collections.Generic.IDictionary<string, object?> Properties { get; init; } = new System.Collections.Generic.Dictionary<string, object?>();
            }
            public sealed record Conflict(string? Detail = null) : IProblemDetailsData
            {
                public string? Title { get; init; }
                public string? Link { get; init; }
                public string? Instance { get; init; }
                public System.Collections.Generic.IDictionary<string, object?> Properties { get; init; } = new System.Collections.Generic.Dictionary<string, object?>();
            }
        }

        namespace Rocket.Surgery.LaunchPad.Validation
        {
            using Errors = System.Collections.Generic.IReadOnlyDictionary<string, Rocket.Surgery.LaunchPad.Foundation.ValidationError[]>;

            public static class ValidationErrors
            {
                public static byte[]? ToUtf8Json(Errors errors) => null;
                public static string? Describe(string? detail, Errors errors) => detail;
                public static System.Collections.Generic.IReadOnlyDictionary<string, object?> ToExtension(Errors errors) =>
                    new System.Collections.Generic.Dictionary<string, object?>();
            }
        }
        """;

    public static IEnumerable<HostCase> Hosts() => Enum.GetValues<HostCase>();

    [Test]
    [MethodDataSource(nameof(Hosts))]
    public async Task Should_Answer_Problem_Cases(HostCase host)
    {
        var contracts = await CompileContracts(
            $$"""
            #nullable enable
            using Keryx;
            using Rocket.Surgery.LaunchPad.Foundation;


            {{Problems}}

            namespace Sample.Contracts
            {
                [System.Runtime.Serialization.DataContract]
                public sealed record RocketModel([property: System.Runtime.Serialization.DataMember(Order = 1)] string Id);

                [System.Runtime.CompilerServices.Union]
                public readonly struct GetRocketResult : System.Runtime.CompilerServices.IUnion
                {
                    public GetRocketResult(RocketModel value) => Value = value;
                    public GetRocketResult(Invalid value) => Value = value;
                    public GetRocketResult(NotFound value) => Value = value;
                    public GetRocketResult(Conflict value) => Value = value;
                    public object? Value { get; }
                }

                public static class UpdateRocket
                {
                    [System.Runtime.Serialization.DataContract]
                    public sealed record Request([property: System.Runtime.Serialization.DataMember(Order = 1)] string Id) : IRequest<GetRocketResult>;
                }
            }
            """,
            typeof(System.Runtime.Serialization.DataContractAttribute).Assembly
        );
        var builder = host switch
        {
            HostCase.MinimalApi => Server(contracts),
            HostCase.Controller => Controllers(contracts),
            HostCase.GrpcService => GrpcServer(contracts),
            HostCase.GraphQLMutation => GraphQLServer(contracts),
            _ => throw new ArgumentOutOfRangeException(nameof(host)),
        };
        var declaration = host switch
        {
            HostCase.MinimalApi => "public static partial class RocketsEndpoints;",
            HostCase.Controller => "public partial class RocketsController;",
            HostCase.GrpcService => "public partial class RocketsService;",
            HostCase.GraphQLMutation => "public partial class RocketsMutations;",
            _ => throw new ArgumentOutOfRangeException(nameof(host)),
        };
        var result = await builder
                          .AddSources($"using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts;\nnamespace Sample.Server\n{{\n    [Operation<UpdateRocket.Request>]\n    {declaration}\n}}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result).UseParameters(host);
    }
}
