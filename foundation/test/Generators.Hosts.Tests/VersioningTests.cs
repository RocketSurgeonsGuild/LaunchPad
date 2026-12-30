namespace Generators.Hosts.Tests;

/// <summary>
///     Versions on hosts and operations are mapped in the path (api/v2/rockets); a host with VersionInQueryString is mapped with Asp.Versioning when
///     the server references it, and reported when it doesn't.
/// </summary>
public class VersioningTests() : GeneratorTest()
{
    private const string Usings = "using Rocket.Surgery.LaunchPad.Api;\nusing Sample.Contracts.Rockets;\n";

    private const string Endpoints = Usings + """
        [OperationHost(Version = "1.0")]
        [Operation<GetRocket.Request>(Version = "2.0")]
        [Operation<CreateRocket.Request>]
        public static partial class RocketsEndpoints;
        """;

    private const string Controller = Usings + """
        [OperationHost(Version = "1.0")]
        [Operation<GetRocket.Request>(Version = "2.0")]
        [Operation<CreateRocket.Request>]
        public partial class RocketsController;
        """;

    // No version on the host: only the operation that declares one gets a segment, and a minor version stays in it.
    private const string MinorVersion = Usings + """
        [Operation<GetRocket.Request>(Version = "2.1")]
        [Operation<CreateRocket.Request>]
        public static partial class RocketsEndpoints;
        """;

    private const string QueryEndpoints = Usings + """
        [OperationHost(Version = "1.0", VersionInQueryString = true)]
        [Operation<GetRocket.Request>(Version = "2.0")]
        [Operation<CreateRocket.Request>]
        public static partial class RocketsEndpoints;
        """;

    private const string QueryController = Usings + """
        [OperationHost(Version = "1.0", VersionInQueryString = true)]
        [Operation<GetRocket.Request>(Version = "2.0")]
        [Operation<CreateRocket.Request>]
        public partial class RocketsController;
        """;

    private static readonly System.Reflection.Assembly[] Versioning =
        [typeof(Asp.Versioning.ApiVersion).Assembly, typeof(Asp.Versioning.Builder.ApiVersionSet).Assembly];

    private static readonly System.Reflection.Assembly[] MvcVersioning = [.. Versioning, typeof(Asp.Versioning.ApiVersioningApplicationModelProvider).Assembly];

    [Test]
    public async Task Should_Map_Versions_In_The_Path_On_Minimal_Api_Endpoints()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Server(Mediator.Keryx, contracts).AddSources(Endpoints).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Map_Versions_In_The_Path_On_Controllers()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Controllers(Mediator.Keryx, contracts).AddSources(Controller).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Leave_Path_Versioned_Controllers_To_Routing_With_Asp_Versioning_Mvc()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Controllers(Mediator.Keryx, contracts).AddReferences(MvcVersioning).AddSources(Controller).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // Asp.Versioning.Http is referenced but maps none of these routes: each endpoint writes its group's version headers and its version's
    // policies itself, before the handler runs.
    [Test]
    public async Task Should_Write_Version_Headers_On_Path_Versioned_Minimal_Api_Endpoints()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Server(Mediator.Keryx, contracts).AddReferences(Versioning).AddSources(Endpoints).Build().GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result);
    }

    [Test]
    public async Task Should_Write_Version_Headers_On_Path_Versioned_Controllers()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Controllers(Mediator.Keryx, contracts).AddReferences(Versioning).AddSources(Controller).Build().GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result);
    }

    [Test]
    public async Task Should_Map_A_Minor_Version_On_An_Unversioned_Host()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Server(Mediator.Keryx, contracts).AddSources(MinorVersion).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Map_Versions_In_The_Query_String_On_Minimal_Api_Endpoints()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Server(Mediator.Keryx, contracts).AddReferences(Versioning).AddSources(QueryEndpoints).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Map_Versions_In_The_Query_String_On_Controllers()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Controllers(Mediator.Keryx, contracts).AddReferences(MvcVersioning).AddSources(QueryController).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Report_Controller_Versions_Without_Asp_Versioning_Mvc()
    {
        // Asp.Versioning.Http brings in the attributes, but MVC only applies them with Asp.Versioning.Mvc.
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await Controllers(Mediator.Keryx, contracts).AddReferences(Versioning).AddSources(QueryController).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }
}
