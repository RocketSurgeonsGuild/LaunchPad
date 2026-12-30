using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Generators.Hosts.Tests;

/// <summary>
///     The generators describe an operation only where the project that declares its host references OpenAPI. In a library without it the
///     operations work and no document describes them, which LPAD1061 says on the host.
/// </summary>
public class LibraryOpenApiTests() : GeneratorTest()
{
    private const string Usings = "using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts.Rockets;\n";

    private const string Switch = "build_property.LaunchPadEnableOpenApi";

    // A second operation doesn't make a second warning.
    private const string Endpoints = Usings + """
        [Operation<GetRocket.Request>]
        [Operation<ListRockets.Request>]
        public static partial class RocketsEndpoints;
        """;

    private const string Controller = Usings + """
        [Operation<GetRocket.Request>]
        [Operation<ListRockets.Request>]
        public partial class RocketsController;
        """;

    private const string Service = Usings + """
        [Operation<GetRocket.Request>]
        public partial class RocketsService;
        """;

    private const string Mutations = Usings + """
        [Operation<CreateRocket.Request>]
        public partial class RocketsMutations;
        """;

    [Test]
    [Arguments(HostCase.MinimalApi, "RocketsEndpoints")]
    [Arguments(HostCase.Controller, "RocketsController")]
    public async Task Should_Warn_On_The_Host_Of_A_Library_Without_OpenApi(HostCase host, string name)
    {
        var diagnostics = await Reported(( await Library(host) ).AddGlobalOption("build_property.OutputType", "Library"));

        await diagnostics.Count.Should().BeEqualTo(1);
        var diagnostic = diagnostics[0];
        await diagnostic.Severity.Should().BeEqualTo(DiagnosticSeverity.Warning);
        await diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan).Should().BeEqualTo(name);
        await diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().BeEqualTo(
            $"No OpenAPI document will describe the operations of {name}, as Server doesn't reference OpenAPI; add a PackageReference to Rocket.Surgery.LaunchPad.OpenApi, or set LaunchPadEnableOpenApi to false in Server if that is intended"
        );
    }

    [Test]
    [Arguments(HostCase.MinimalApi)]
    [Arguments(HostCase.Controller)]
    public async Task Should_Not_Warn_Where_The_Library_References_OpenApi(HostCase host)
    {
        var library = ( await Library(host) ).AddReferences(typeof(Microsoft.AspNetCore.OpenApi.OpenApiOptions).Assembly, typeof(Microsoft.OpenApi.OpenApiOperation).Assembly);

        await ( await Reported(library) ).Should().BeEmpty();
    }

    [Test]
    [Arguments(HostCase.MinimalApi, "false")]
    [Arguments(HostCase.Controller, "false")]
    [Arguments(HostCase.MinimalApi, "False")]
    public async Task Should_Not_Warn_Where_The_Library_Leaves_OpenApi_Out(HostCase host, string value) =>
        await ( await Reported(( await Library(host) ).AddGlobalOption(Switch, value)) ).Should().BeEmpty();

    /// <summary>The SDK sets the switch to true where the project doesn't mention it.</summary>
    [Test]
    public async Task Should_Warn_Where_The_Switch_Is_On() =>
        await ( await Reported(( await Library(HostCase.MinimalApi) ).AddGlobalOption(Switch, "true")) ).Count.Should().BeEqualTo(1);

    [Test]
    [Arguments(HostCase.GrpcService)]
    [Arguments(HostCase.GraphQLMutation)]
    public async Task Should_Not_Warn_About_A_Host_That_No_Document_Describes(HostCase host) =>
        await ( await Reported(await Library(host)) ).Should().BeEmpty();

    [Test]
    [Arguments("[OperationHost] public static partial class RocketsEndpoints;")]
    [Arguments("public static partial class RocketsEndpoints;")]
    public async Task Should_Not_Warn_About_A_Host_Without_Operations(string host) =>
        await ( await Reported(( await Server() ).AddSources("using Rocket.Surgery.LaunchPad.Api;\n" + host)) ).Should().BeEmpty();

    [Test]
    [Arguments("build_property.OutputType", "Exe")]
    [Arguments("build_property.OutputType", "WinExe")]
    [Arguments("build_property.IsTestProject", "true")]
    public async Task Should_Not_Warn_In_An_Application_Or_A_Test_Project(string property, string value) =>
        await ( await Reported(( await Library(HostCase.MinimalApi) ).AddGlobalOption(property, value)) ).Should().BeEmpty();

    /// <summary>A build that doesn't hand over its output type is an application where the compiler makes one.</summary>
    [Test]
    public async Task Should_Not_Warn_Where_The_Compiler_Makes_An_Executable() =>
        await ( await Reported(( await Library(HostCase.MinimalApi) ).AddSources("return;").AsExecutable()) ).Should().BeEmpty();

    /// <summary>Without the mediator the host serves nothing, which is LPAD1002.</summary>
    [Test]
    public async Task Should_Not_Warn_About_A_Host_That_Serves_Nothing()
    {
        ReferencesMediator = false;

        await ( await Reported(await Library(HostCase.MinimalApi)) ).Should().BeEmpty();
    }

    private async Task<TestProjectBuilder> Server() => Server(Mediator.Keryx, await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx))).AddGlobalOption(Switch, "");

    private async Task<TestProjectBuilder> Library(HostCase host)
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var (server, source) = host switch
        {
            HostCase.MinimalApi => (Server(Mediator.Keryx, contracts), Endpoints),
            HostCase.Controller => (Controllers(Mediator.Keryx, contracts), Controller),
            HostCase.GrpcService => (GrpcServer(Mediator.Keryx, contracts), Service),
            HostCase.GraphQLMutation => (GraphQLServer(Mediator.Keryx, contracts), Mutations),
            _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
        };
        return server.AddSources(source).AddGlobalOption(Switch, "");
    }

    private async Task<IReadOnlyList<Diagnostic>> Reported(TestProjectBuilder project)
    {
        var result = await project.Build().GenerateAsync(TestContext.CancellationToken);
        return [.. result.AnalyzerResults.SelectMany(analyzer => analyzer.Value.Diagnostics).Where(diagnostic => diagnostic.Id == "LPAD1061")];
    }
}
