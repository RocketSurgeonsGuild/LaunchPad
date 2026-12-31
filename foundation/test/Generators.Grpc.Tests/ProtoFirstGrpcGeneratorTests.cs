namespace Generators.Grpc.Tests;

/// <summary>
///     Proto-first gRPC hosts: a host deriving the service base Grpc.Tools generated from a <c>.proto</c> gets an override per listed operation,
///     mapping the proto messages through the ZeroAlloc.Mapping mappings the user declares.
/// </summary>
/// <remarks>
///     Grpc.Tools and ZeroAlloc.Mapping's generator don't run in these tests: <see cref="ProtoFirst" /> writes out an abridged version of what
///     they would generate (the messages, the service base, the <c>Map</c> methods).
/// </remarks>
public class ProtoFirstGrpcGeneratorTests() : GeneratorTest()
{
    [Test]
    public async Task Should_Generate_A_Service()
    {
        var contracts = await CompileContracts(Contracts.Source);
        var result = await ProtoGrpcServer(contracts)
                          .AddSources(ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings, ProtoFirst.Host(ProtoFirst.RocketsOperations))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // The union operations: a unary union, a stream of unions and a union whose value case is void. NotReady is mapped to a proto message, so it
    // travels in the case-bin trailer; RocketNotFound isn't, so only its name and status do.
    [Test]
    public async Task Should_Answer_Union_Cases()
    {
        var contracts = await CompileContracts(UnionContracts.For(), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var result = await ProtoGrpcServer(contracts)
                          .AddSources(ProtoFirst.LaunchesProto, ProtoFirst.LaunchesMappings(), ProtoFirst.Host("[Operation<LaunchRocket.Request>]\n[Operation<ListLaunches.Request>]\n[Operation<DeleteRocket.Request>]", "Launches"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    [Arguments("LPAD1002")]
    [Arguments("LPAD1040")]
    [Arguments("LPAD1041")]
    [Arguments("LPAD1042")]
    [Arguments("LPAD1043")]
    [Arguments("LPAD1044")]
    [Arguments("LPAD1021")]
    public async Task Should_Report(string id)
    {
        if (id == "LPAD1044")
        {
            await ShouldReportInPlace();
            return;
        }

        // The server of LPAD1002 doesn't reference Keryx; its contracts do.
        ReferencesMediator = id != "LPAD1002";
        var contracts = await CompileContracts(Contracts.Source);
        string[] sources = id switch
        {
            "LPAD1002" => [ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings, ProtoFirst.Host("[Operation<GetRocket.Request>]")],
            // The operation's name matches no rpc of the service base.
            "LPAD1040" => [ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings, ProtoFirst.Host("[Operation<GetRocket.Request>(Name = \"FindRocket\")]")],
            // The project doesn't reference ZeroAlloc.Mapping (and so declares no mappings).
            "LPAD1041" => [ProtoFirst.RocketsProto, ProtoFirst.Host("[Operation<GetRocket.Request>]")],
            // A stream operation on a unary rpc.
            "LPAD1042" => [ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings, ProtoFirst.Host("[Operation<ListRockets.Request>(Name = \"GetRocket\")]")],
            // No mappings declared: the request's and the response's are both reported.
            "LPAD1043" => [ProtoFirst.RocketsProto, ProtoFirst.Host("[Operation<GetRocket.Request>]")],
            // The service's name comes from the .proto, so Group doesn't apply.
            "LPAD1021" => [ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings, ProtoFirst.Host("[OperationHost(Group = \"fleet\")]\n[Operation<GetRocket.Request>]")],
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
        };
        var result = await ProtoGrpcServer(contracts, mapping: id != "LPAD1041").AddSources(sources).Build().GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseParameters(id));
    }

    // The request is what the mapping makes of the message, and the server fills it as any other.
    [Test]
    [Arguments("[ApiIgnore] public int Bags { get; init; }", "")]
    [Arguments("[ApiIgnore] public int Bags { get; private init; }", "LPAD1006")]
    [Arguments("[ApiIgnore] public int Bags { get; } = 1;", "LPAD1006")]
    [Arguments("public Place? Seat { get; init; }", "LPAD1062")]
    public async Task Should_Fill_The_Members_Of_The_Server(string member, string expected)
    {
        const string request = "Request(System.Guid Id) : IRequest<RocketModel?>";
        var contracts = await CompileContracts(Contracts.Source.Replace(request, $"{request} {{ {member} public sealed record Place([property: ApiIgnore] int Bags); }} public readonly record struct Other()", StringComparison.Ordinal));
        var result = await ProtoGrpcServer(contracts)
                          .AddSources(ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings, ProtoFirst.Host("[Operation<GetRocket.Request>]"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await string.Join(' ', result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id)).Should().BeEqualTo(expected);
        await result.Results.Values.SelectMany(r => r.SyntaxTrees).Any(tree => tree.ToString().Contains("__request with", StringComparison.Ordinal)).Should().BeEqualTo(expected.Length == 0);
    }

    // A service the application may not have is null then.
    [Test]
    [Arguments("[ApiService] public System.TimeProvider Clock { get; init; } = null!;", "GetRequiredService<TimeProvider>()")]
    [Arguments("[ApiService] public System.TimeProvider? Clock { get; init; }", "GetService<TimeProvider>()")]
    public async Task Should_Fill_A_Service(string member, string expected)
    {
        const string request = "Request(System.Guid Id) : IRequest<RocketModel?>";
        var contracts = await CompileContracts(Contracts.Source.Replace(request, $"{request} {{ {member} }} public readonly record struct Other()", StringComparison.Ordinal));
        var result = await ProtoGrpcServer(contracts)
                          .AddSources(ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings, ProtoFirst.Host("[Operation<GetRocket.Request>]"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.ToString()).Should().BeEmpty();
        var server = string.Join('\n', result.Results.Values.SelectMany(r => r.SyntaxTrees).Select(tree => tree.ToString()));
        await server[server.IndexOf("__request with", StringComparison.Ordinal)..].Should().Contain("Clock = ").And.Contain(expected);
    }

    // An error case mapped to a proto message without the update-in-place form, which ZeroAlloc.Mapping's constructor form would leave empty.
    private async Task ShouldReportInPlace()
    {
        var contracts = await CompileContracts(UnionContracts.For(), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var result = await ProtoGrpcServer(contracts)
                          .AddSources(ProtoFirst.LaunchesProto, ProtoFirst.LaunchesMappings(inPlace: false), ProtoFirst.Host("[Operation<LaunchRocket.Request>]", "Launches"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseParameters("LPAD1044"));
    }
}
