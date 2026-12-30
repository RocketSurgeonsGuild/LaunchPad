using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Api.CodeFixes;

namespace Generators.Hosts.Tests;

/// <summary>
///     Every diagnostic, on every kind of host it can be reported for, with Keryx: each case compiles a contracts project and a
///     host built to raise exactly that diagnostic, and snapshots the reported diagnostics and the generated code into
///     <c>snapshots/diagnostics/{id}.{host}.{mediator}</c>.
/// </summary>
public class DiagnosticMatrixTests() : GeneratorTest()
{
    private static readonly Mediator[] BuiltIn =
        [Mediator.Keryx];

    private static readonly HostCase[] AllHosts = Enum.GetValues<HostCase>();
    private static readonly HostCase[] Http = [HostCase.MinimalApi, HostCase.Controller];

    /// <summary>The hosts and mediators each diagnostic can be reported for.</summary>
    private static readonly (string Id, HostCase[] Hosts, Mediator[] Mediators)[] Applicability =
    [
        ("LPAD1001", AllHosts, BuiltIn),
        ("LPAD1002", AllHosts, BuiltIn),
        ("LPAD1003", Http, BuiltIn),
        ("LPAD1004", Http, BuiltIn),
        ("LPAD1005", Http, BuiltIn),
        ("LPAD1006", Http, BuiltIn),
        ("LPAD1007", Http, BuiltIn),
        ("LPAD1008", Http, BuiltIn),
        ("LPAD1009", [HostCase.GraphQLMutation], BuiltIn),
        ("LPAD1010", AllHosts, BuiltIn),
        ("LPAD1014", [HostCase.GrpcService], BuiltIn),
        ("LPAD1015", [HostCase.GraphQLMutation], BuiltIn),
        ("LPAD1017", [HostCase.GrpcService, HostCase.GraphQLMutation], BuiltIn),
        ("LPAD1019", [HostCase.GraphQLMutation], BuiltIn),
        ("LPAD1020", AllHosts, BuiltIn),
        ("LPAD1021", [HostCase.GrpcService, HostCase.GraphQLMutation], BuiltIn),
        ("LPAD1023", Http, BuiltIn),
        ("LPAD1024", Http, BuiltIn),
        ("LPAD1028", AllHosts, BuiltIn),
        ("LPAD1056", [HostCase.GraphQLMutation], BuiltIn),
        ("LPAD1057", AllHosts, BuiltIn),
        ("LPAD1058", [HostCase.MinimalApi, HostCase.GraphQLMutation], BuiltIn),
        ("LPAD1059", AllHosts, BuiltIn),
    ];

    public static IEnumerable<(string Id, HostCase Host, Mediator Mediator)> Cases() =>
        from row in Applicability from host in row.Hosts from mediator in row.Mediators select (row.Id, host, mediator);

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Report(string id, HostCase host, Mediator mediator)
    {
        var fixture = Fixture(id, host, mediator);
        // The code fix case needs a single document (see AttributesInHostSource).
        AttributesInHostSource = id == "LPAD1010";
        // The server of LPAD1002 doesn't reference Keryx; its contracts do.
        ReferencesMediator = id != "LPAD1002";
        var contracts = await CompileContracts(mediator, MatrixContracts.For(mediator, fixture.DataContracts), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var builder = Builder(fixture.Builder ?? host, mediator, contracts);
        if (fixture.Configure is { } configure) builder = configure(builder);
        var result = await builder.AddSources(Source(fixture.Host) + ( AttributesInHostSource ? "\n" + AttributeSources : "" )).Build().GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseDirectory(Path.Combine("snapshots", "diagnostics")).UseFileName($"{id}.{host}.{mediator}"));
    }

    /// <summary>What a case declares: the host source, how the contracts are written, and how the compilation is set up.</summary>
    private sealed record Case(
        string Host,
        bool DataContracts = true,
        Func<TestProjectBuilder, TestProjectBuilder>? Configure = null,
        HostCase? Builder = null
    );

    private Case Fixture(string id, HostCase host, Mediator mediator)
    {
        var op = Operation(host);
        return id switch
        {
            // The request implements none of Keryx's request interfaces.
            "LPAD1001" => new($"[Operation<OrphanRocket.Request>] {Declare(host)}"),
            // The server doesn't reference Keryx (see ReferencesMediator).
            "LPAD1002" => new($"[Operation<{op}.Request>] {Declare(host)}"),
            "LPAD1003" => new($"[Operation<GetRocket.Request>(Route = \"{{rocketId}}\")] {Declare(host)}"),
            "LPAD1004" => new($"[Operation<LocateRocket.Request>(Route = \"locate\")] {Declare(host)}"),
            "LPAD1005" => new($"[Operation<SearchRockets.Request>] {Declare(host)}"),
            "LPAD1006" => new($"[Operation<GetRocketSnapshot.Request>] {Declare(host)}"),
            "LPAD1007" => new($"[Operation<GetRocketByCode.Request>] {Declare(host)}"),
            "LPAD1008" => new($"[Operation<GetRocket.Request>] [Operation<FindRocket.Request>] {Declare(host)}"),
            "LPAD1009" => new($"[Operation<CreateRocket.Request>] {Declare(host)} [Operation<CreateRocket.Request>] {Declare(host, "Fleet")}"),
            // With the code fix, so the snapshot shows the host it makes partial (and static, for Minimal API).
            "LPAD1010" => new(
                $"[Operation<{op}.Request>] {Declare(host, partial: false)}",
                // The server of a Minimal API host that isn't partial isn't generated, so it has no other part.
                Configure: builder => builder.WithCodeFix<MakeHostPartialCodeFix>().ExpectCompilerDiagnostics(host == HostCase.MinimalApi ? [] : ["CS0260"])
            ),
            "LPAD1014" => new($"[Operation<{op}.Request>] {Declare(host)}", DataContracts: false),
            "LPAD1015" => new($"[Operation<ListRockets.Request>(Name = \"CreateRockets\")] {Declare(host)}"),
            // The host's transport library isn't referenced: a gRPC or GraphQL host in a project without protobuf-net.Grpc or HotChocolate. The
            // ASP.NET Core libraries of the other transports are part of every test compilation.
            "LPAD1017" => new($"[Operation<{op}.Request>] {Declare(host)}", Builder: HostCase.MinimalApi),
            "LPAD1019" => new($"[Operation<GetRocket.Request>] {Declare(host)}"),
            "LPAD1020" => new($"[Operation<{op}.Request>(Input = typeof(RocketModel))] {Declare(host)}"),
            "LPAD1021" => new($"[OperationHost(RoutePrefix = \"fleet\")] [Operation<{op}.Request>] {Declare(host)}"),
            "LPAD1023" => new($"[Operation<CreateRocket.Request>] {Declare(host)}"),
            "LPAD1024" => new($"[OperationHost(Version = \"1.0\", VersionInQueryString = true)] [Operation<GetRocket.Request>] {Declare(host)}"),
            // A union error case whose name implies no status and that has no [ApiError].
            "LPAD1028" => new($"[Operation<LaunchRocket.Request>] {Declare(host)}"),
            // The operations with an error are left out of the server, and the one beside them stays.
            "LPAD1056" => new($"[Operation<{op}.Request>(Policy = [\"crew\"], AuthenticationSchemes = [\"Badge\"])] [Operation<DeleteRocket.Request>(Policy = [\"crew\"])] {Declare(host)}"),
            "LPAD1057" => new($"[Operation<{op}.Request>(AllowAnonymous = true, Policy = [\"crew\"], Roles = [\"pilot\"])] [Operation<DeleteRocket.Request>(AllowAnonymous = true)] {Declare(host)}"),
            // Nothing of a host whose own authorization is ignored is served.
            "LPAD1058" => new($"[Microsoft.AspNetCore.Authorization.Authorize(\"crew\")] [Operation<{op}.Request>] {Declare(host)}"),
            // The constant is one another source generator would write.
            "LPAD1059" => new(
                $"[Operation<{op}.Request>(Policy = [\"crew\", Policies.Admin])] [Operation<DeleteRocket.Request>(Policy = [\"crew\"])] {Declare(host)}",
                Configure: builder => builder.ExpectCompilerDiagnostics("CS0103")
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
        };
    }

    // GraphQL hosts only carry mutations.
    private static string Operation(HostCase host) => host == HostCase.GraphQLMutation ? "CreateRocket" : "GetRocket";

    private static string Name(HostCase host, string noun = "Rockets") => noun + host switch
    {
        HostCase.MinimalApi => "Endpoints",
        HostCase.Controller => "Controller",
        HostCase.GrpcService => "Service",
        HostCase.GraphQLMutation => "Mutations",
        _ => throw new ArgumentOutOfRangeException(nameof(host)),
    };

    private static string Declare(HostCase host, string noun = "Rockets", bool partial = true, string? body = null)
    {
        var modifiers = (host, partial) switch
        {
            (HostCase.MinimalApi, true) => "public static partial class",
            (HostCase.MinimalApi, false) => "public partial class",
            (_, true) => "public partial class",
            (_, false) => "public class",
        };
        return $"{modifiers} {Name(host, noun)}{( body is null ? ";" : $" {{ {body} }}" )}";
    }

    private static string Source(string body) => $$"""
        #nullable enable
        using Rocket.Surgery.LaunchPad.Api;
        using Sample.Contracts.Rockets;



        namespace Sample.Host
        {
            {{body}}
        }
        """;

    private TestProjectBuilder Builder(HostCase host, Mediator mediator, MetadataReference contracts) => host switch
    {
        HostCase.MinimalApi => Server(mediator, contracts),
        HostCase.Controller => Controllers(mediator, contracts),
        HostCase.GrpcService => GrpcServer(mediator, contracts),
        HostCase.GraphQLMutation => GraphQLServer(mediator, contracts),
        _ => throw new ArgumentOutOfRangeException(nameof(host)),
    };
}
