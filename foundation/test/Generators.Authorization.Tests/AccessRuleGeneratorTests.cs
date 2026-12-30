using System.Reflection;

using Microsoft.CodeAnalysis;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

namespace Generators.Authorization.Tests;

/// <summary>
///     The access rules of a request as each server carries them. What a running server does with them is in <c>GeneratedEndpointTests</c> of
///     <c>Authorization.AspNetCore.Tests</c>.
/// </summary>
public class AccessRuleGeneratorTests() : GeneratorTest()
{
    // One operation for each kind of rule, one that inherits its rule, one that anyone may send, one that says nothing and one with settings of its own.
    private const string Operations = """
        [Operation<GetRocket.Request>]
        [Operation<ListRockets.Request>]
        [Operation<CreateRocket.Request>]
        [Operation<EditRocket.Request>(Policy = ["crew"], AuthenticationSchemes = ["Badge"])]
        [Operation<DeleteRocket.Request>]
        [Operation<GetWeather.Request>]
        [Operation<GetNews.Request>]
        """;

    private const string Requests = """
        #nullable enable
        using System.Runtime.Serialization;
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Authorization;

        namespace Sample.Contracts.Rockets
        {
            [DataContract] public sealed record RocketModel([property: DataMember(Order = 1)] string Name);

            [RequireScope("rockets:write")] public abstract record RocketCommand;

            public static class GetRocket { [RequireScope("rockets:read")] [DataContract] public sealed record Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest<RocketModel>; }
            public static class ListRockets { [RequireAnyScope("rockets:read", "rockets:admin")] [DataContract] public sealed record Request : IStreamRequest<RocketModel>; }
            public static class CreateRocket { [DataContract] public sealed record Request([property: DataMember(Order = 1)] string Name) : RocketCommand, IRequest<RocketModel>; }
            public static class EditRocket { [RequirePolicy("Director")] [DataContract] public sealed record Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest<RocketModel>; }
            public static class DeleteRocket { [RequireSignedIn] [DataContract] public sealed record Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest; }
            public static class GetWeather { [AllowAnonymousRequest] [DataContract] public sealed record Request : IRequest<RocketModel>; }
            public static class GetNews { [DataContract] public sealed record Request : IRequest<RocketModel>; }
        }
        """;

    [Test]
    [Arguments("MinimalApi")]
    [Arguments("Controller")]
    [Arguments("GrpcService")]
    public async Task Should_Put_The_Rules_On_The_Endpoints(string host) =>
        await Verify(await Generate(host, Operations)).UseParameters(host);

    [Test]
    public async Task Should_Put_The_Rules_On_The_Rpcs_Of_A_Proto_First_Service()
    {
        // The .proto and its mappings are those of the shared contracts.
        const string request = "[ApiOperation(Summary = \"Load a rocket\")]";
        var contracts = Contracts.For(Mediator.Keryx).Replace(request, $"[Rocket.Surgery.LaunchPad.Authorization.RequireScope(\"rockets:read\")] {request}", StringComparison.Ordinal);
        var generated = await Generated("GrpcProtoService", ProtoFirst.RocketsOperations, expected: null, contracts: contracts);

        await generated.Should().Contain($"{AccessOf("GetRocket")}]");
        await generated.Should().Contain("DeleteRocket(");
        await generated.Should().NotContain(AccessOf("DeleteRocket"));
    }

    // The mediator refuses without the package for ASP.NET Core, and the server still compiles.
    [Test]
    [Arguments("MinimalApi")]
    [Arguments("Controller")]
    [Arguments("GrpcService")]
    public async Task Should_Leave_The_Rules_To_The_Mediator_Without_The_Package(string host)
    {
        var generated = await Generated(host, Operations, expected: null, package: false);

        await generated.Should().Contain("CreateRocket.Request");
        await generated.Should().NotContain("RequireAccessOf");
    }

    // ASP.NET Core would turn the rule off at the endpoint. The error can be turned off, so the operation is left out as well.
    [Test]
    [MatrixDataSource]
    public async Task Should_Not_Serve_A_Rule_To_Anyone(
        [Matrix("MinimalApi", "Controller", "GrpcService", "GraphQLMutation")] string host,
        [Matrix("CreateRocket", "EditRocket", "DeleteRocket")] string guarded,
        [Matrix(true, false)] bool package
    )
    {
        var generated = await Generated(host, $"[Operation<{guarded}.Request>(AllowAnonymous = true)] [Operation<GetWeather.Request>(AllowAnonymous = true)]", expected: "LPAD1060", package: package);

        await generated.Should().NotContain($"{guarded}.Request");
        // A GraphQL host has no queries, so the weather isn't on it either.
        if (host != "GraphQLMutation") await generated.Should().Contain("GetWeather.Request");
    }

    [Test]
    [Arguments("Controller", "[Microsoft.AspNetCore.Authorization.AllowAnonymous] public partial class RocketsController;")]
    [Arguments("Controller", "public partial class RocketsController : OpenHost; [Microsoft.AspNetCore.Authorization.AllowAnonymous] public abstract class OpenHost : Microsoft.AspNetCore.Mvc.ControllerBase;")]
    [Arguments("GrpcService", "[Microsoft.AspNetCore.Authorization.AllowAnonymous] public partial class RocketsService;")]
    public async Task Should_Not_Serve_A_Rule_On_A_Host_That_Lets_Anyone_In(string host, string declaration)
    {
        var generated = await Generated(host, "[Operation<CreateRocket.Request>] [Operation<GetWeather.Request>]", expected: "LPAD1060", declaration);

        await generated.Should().NotContain("CreateRocket.Request");
        await generated.Should().Contain("GetWeather.Request");
    }

    [Test]
    public async Task Should_Say_What_Lets_Anyone_In()
    {
        var result = await Generate(
            "Controller",
            "[Operation<CreateRocket.Request>(AllowAnonymous = true)] [Operation<ListRockets.Request>] [Operation<GetWeather.Request>]",
            "[Microsoft.AspNetCore.Authorization.AllowAnonymous] public partial class RocketsController;"
        );

        await VerifyDiagnostics(result);
    }

    private static string AccessOf(string operation) => $"global::Rocket.Surgery.LaunchPad.Authorization.AspNetCore.RequireAccessOf<global::Sample.Contracts.Rockets.{operation}.Request>";

    private async Task<string> Generated(string host, string operations, string? expected, string? declared = null, string contracts = Requests, bool package = true)
    {
        var result = await Generate(host, operations, declared, contracts, package);
        await result.Results.Values.SelectMany(r => r.Diagnostics).Where(d => d.Id.StartsWith("LPAD105", StringComparison.Ordinal) || d.Id == "LPAD1060").Select(d => d.Id).Should().BeEquivalentTo(expected is null ? [] : new[] { expected });
        await result.FinalDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error && d.Id.StartsWith("CS", StringComparison.Ordinal)).Should().BeEmpty();
        return string.Concat(result.FinalCompilation.SyntaxTrees.Where(t => t.FilePath.EndsWith(".g.cs", StringComparison.Ordinal)).Select(t => t.ToString()));
    }

    private async Task<GeneratorTestResults> Generate(string host, string operations, string? declaration = null, string source = Requests, bool package = true)
    {
        Assembly[] rules = [typeof(RequireScopeAttribute).Assembly];
        var contracts = await CompileContracts(Mediator.Keryx, source, [.. rules, typeof(System.Runtime.Serialization.DataContractAttribute).Assembly]);
        var builder = host switch
        {
            "MinimalApi" => Server(Mediator.Keryx, contracts).AddReferences(OpenApi),
            "Controller" => Controllers(Mediator.Keryx, contracts).AddReferences(OpenApi),
            "GrpcService" => GrpcServer(Mediator.Keryx, contracts),
            "GrpcProtoService" => ProtoGrpcServer(Mediator.Keryx, contracts).AddSources(ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings),
            _ => GraphQLServer(Mediator.Keryx, contracts),
        };
        return await builder.AddReferences(rules)
                            .AddReferences(package ? [typeof(RequireAccessOfAttribute<>).Assembly] : [])
                            .AddSources(
                                 $$"""
                                 #nullable enable
                                 using Rocket.Surgery.LaunchPad.Api;
                                 using Sample.Contracts.Rockets;

                                 namespace Sample.Server
                                 {
                                     {{operations}}
                                     {{declaration ?? Declaration(host)}}
                                 }
                                 """
                             )
                            .Build()
                            .GenerateAsync(TestContext.CancellationToken);
    }

    private static string Declaration(string host) =>
        host switch
        {
            "MinimalApi" => "public static partial class RocketsEndpoints;",
            "Controller" => "public partial class RocketsController;",
            "GrpcService" => "public partial class RocketsService;",
            "GrpcProtoService" => "public partial class RocketsService : Sample.Protos.Rockets.RocketsBase;",
            _ => "public partial class RocketsMutations;",
        };

    private static readonly Assembly[] OpenApi = [typeof(Microsoft.AspNetCore.OpenApi.OpenApiOperationTransformerContext).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly];
}
