using System.Text.RegularExpressions;

namespace Generators.Grpc.Tests;

/// <summary>
///     gRPC and GraphQL carry a request as one value, so the attributes that say where HTTP binds a member from say nothing there, and a request
///     that is served over HTTP too can have them. What HTTP says of such members, one by one, is in <c>BindingReaderTests</c>.
/// </summary>
public class HttpBindingAttributeTests() : GeneratorTest()
{
    // A type no text can carry, and an initializer that only the one who makes the object can call: over HTTP both are errors.
    private const string Request = """
        #nullable enable
        using System;
        using System.Runtime.Serialization;
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;
        using Sample.Contracts.Rockets;

        // Foundation's, which these servers don't reference and the generators know by name.
        namespace Rocket.Surgery.LaunchPad.Foundation { public interface IIdempotent { string? IdempotencyKey { get; } } }

        namespace Sample.Server
        {
            [DataContract] public sealed class Crew { [DataMember(Order = 1)] public string Name { get; set; } = ""; }

            public static class RenameRocket
            {
                [DataContract]
                public sealed class Request : IRequest<RocketModel>, Rocket.Surgery.LaunchPad.Foundation.IIdempotent
                {
                    [DataMember(Order = 1), ApiRoute] public Guid Id { get; init; }
                    [DataMember(Order = 2), ApiQuery] public Crew? Crew { get; init; }
                    [DataMember(Order = 3), ApiHeader] public string[]? Names { get; init; }
                    [DataMember(Order = 4), ApiHeader] public Crew? Captain { get; init; }
                    [DataMember(Order = 5), Microsoft.AspNetCore.Mvc.FromRoute] public string? Pad { get; init; }
                    [DataMember(Order = 6), IfMatch] public string? Version { get; init; }
                    [DataMember(Order = 7)] public string? IdempotencyKey { get; init; }
                }
            }
        }
        """;

    private const string ProtoMappings = """
        namespace Sample.Server
        {
            [ZeroAlloc.Mapping.Map<Sample.Protos.EditRocketRequest, RenameRocket.Request>]
            public static partial class RenameMappings;

            public static partial class RenameMappings
            {
                public static RenameRocket.Request Map(Sample.Protos.EditRocketRequest src) => new() { Id = System.Guid.Parse(src.Id) };
            }
        }
        """;

    private static string Host(string declaration) => $$"""
        namespace Sample.Server
        {
            [Rocket.Surgery.LaunchPad.Api.Operation<RenameRocket.Request>]
            {{declaration}}
        }
        """;

    [Test]
    public async Task Should_Serve_The_Request_Over_Code_First_Grpc() =>
        // A response with a data contract, which code-first gRPC asks for.
        await ShouldServe(
            GrpcServer(await CompileContracts(UnionContracts.For(), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly))
               .AddSources(Request, Host("public partial class RocketsGrpcService;"))
        );

    [Test]
    public async Task Should_Serve_The_Request_Over_Proto_First_Grpc() =>
        await ShouldServe(
            ProtoGrpcServer(await CompileContracts(Contracts.Source))
               .AddSources(
                    Request,
                    ProtoFirst.RocketsProto,
                    ProtoFirst.RocketsMappings,
                    ProtoMappings,
                    ProtoFirst.Host("[Operation<RenameRocket.Request>(Name = \"EditRocket\")]")
                )
        );

    [Test]
    public async Task Should_Serve_The_Request_Over_GraphQL() =>
        await ShouldServe(GraphQLServer(await CompileContracts(Contracts.Source)).AddSources(Request, Host("public partial class RocketsMutations;")));

    private async Task ShouldServe(TestProjectBuilder server)
    {
        var result = await server.Build().GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.ToString()).Should().BeEmpty();
        await result.Results.Values.SelectMany(r => r.SyntaxTrees).Any(tree => Regex.IsMatch(tree.ToString(), @"\.Send(<[^(]*>)?\(")).Should().BeTrue();
    }
}
