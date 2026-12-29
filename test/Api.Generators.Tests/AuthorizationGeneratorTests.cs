namespace Api.Generators.Tests;

/// <summary>
///     The authorization settings of <c>[Operation&lt;T&gt;]</c> as each server carries them. What a running server does with them is in
///     <c>AuthorizationTests</c> of the functional tests; the errors are in <see cref="DiagnosticMatrixTests" /> too.
/// </summary>
public class AuthorizationGeneratorTests() : GeneratorTest()
{
    private const string Settings = """
        [Operation<GetRocket.Request>(AllowAnonymous = true)]
        [Operation<ListRockets.Request>(Policy = ["crew", "night"])]
        [Operation<CreateRocket.Request>(Roles = ["pilot", "engineer"])]
        [Operation<EditRocket.Request>(Policy = ["crew"], Roles = ["pilot"], AuthenticationSchemes = ["Badge"])]
        [Operation<DeleteRocket.Request>(AuthenticationSchemes = ["Badge", "Bearer"])]
        """;

    [Test]
    public async Task Should_Put_The_Settings_On_The_Methods_Of_A_Service()
    {
        var contracts = await CompileContracts(Mediator.Keryx, MatrixContracts.For(Mediator.Keryx, dataContracts: true), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var result = await GrpcServer(Mediator.Keryx, contracts).AddSources(Host(Settings, "public partial class RocketsService;")).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Put_The_Settings_On_The_Rpcs_Of_A_Proto_First_Service()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await ProtoGrpcServer(Mediator.Keryx, contracts)
                          .AddSources(ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings, ProtoFirst.Host(Settings))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // The rpc is left to the service base, which answers Unimplemented.
    [Test]
    public async Task Should_Leave_Out_A_Contradicting_Rpc()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await ProtoGrpcServer(Mediator.Keryx, contracts)
                          .AddSources(ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings, ProtoFirst.Host("[Operation<GetRocket.Request>(AllowAnonymous = true, AuthenticationSchemes = [\"Badge\"])]"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    // An attribute of the application's own, and one a GraphQL host inherits, are as ignored as [Authorize] on the host itself.
    [Test]
    [Arguments("MinimalApi")]
    [Arguments("GraphQLMutation")]
    public async Task Should_Report_An_Ignored_Attribute_Of_The_Application(string host)
    {
        const string attribute = """
            public sealed class CrewOnlyAttribute() : Microsoft.AspNetCore.Authorization.AuthorizeAttribute("crew");
            """;
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var builder = host == "MinimalApi" ? Server(Mediator.Keryx, contracts) : GraphQLServer(Mediator.Keryx, contracts);
        var source = host == "MinimalApi"
            ? Host("[CrewOnly] [Operation<CreateRocket.Request>]", $"public static partial class RocketsEndpoints; {attribute}")
            : Host("[Operation<CreateRocket.Request>]", $"public partial class RocketsMutations : CrewHost; [CrewOnly] public abstract class CrewHost; {attribute}");
        var result = await builder.AddSources(source).Build().GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseParameters(host));
    }

    // Each would ask for less than it says, or fail the generator, if it were read as a setting that isn't there.
    [Test]
    [MatrixDataSource]
    public async Task Should_Not_Serve_A_Setting_It_Cannot_Read(
        [Matrix("MinimalApi", "Controller", "GrpcService", "GraphQLMutation")] string host,
        [Matrix(
            "Policy = [null!]",
            "Policy = [\"\"]",
            "Policy = [\"crew\", \" \"]",
            "Policy = []",
            "Policy = null!",
            "Policy = [Missing.Policy]",
            "Policy = [\"crew\", Missing.Policy + \"2\"]",
            "Policy = Missing.Policies",
            "Roles = [\"pilot,engineer\"]",
            "Roles = [Missing.Role]",
            "AuthenticationSchemes = [\" \"]",
            "AuthenticationSchemes = [\"Badge,Bearer\"]",
            "AuthenticationSchemes = [Missing.Scheme]",
            "AllowAnonymous = Missing.Anonymous",
            "AllowAnonymous = true, Policy = [Missing.Policy]"
        )]
        string settings
    )
    {
        var generated = await Generated(host, "", settings, expected: "LPAD1059");

        await generated.Contains("CreateRocket.Request", StringComparison.Ordinal).Should().BeFalse();
        await generated.Contains("DeleteRocket.Request", StringComparison.Ordinal).Should().BeTrue();
    }

    // A policy is one name, whatever it holds.
    [Test]
    public async Task Should_Accept_A_Policy_With_A_Comma()
    {
        var generated = await Generated("GrpcService", "", "Policy = [\"crew, night\"]", expected: null);

        await generated.Contains("Policy = \"crew, night\"", StringComparison.Ordinal).Should().BeTrue();
    }

    // [AllowAnonymous] on the class would win over the operation's own settings; an operation without any is what it says.
    [Test]
    [Arguments("Controller", "public partial class RocketsController;", "[Microsoft.AspNetCore.Authorization.AllowAnonymous]")]
    [Arguments("Controller", "public partial class RocketsController : OpenHost;", "")]
    [Arguments("GrpcService", "public partial class RocketsService;", "[Open]")]
    [Arguments("GrpcService", "public partial class RocketsService : OpenHost;", "")]
    public async Task Should_Not_Serve_A_Setting_The_Class_Turns_Off(string host, string declaration, string attribute)
    {
        const string types = """
            [Open] public abstract class OpenHost;
            [System.AttributeUsage(System.AttributeTargets.Class)] public sealed class OpenAttribute : System.Attribute, Microsoft.AspNetCore.Authorization.IAllowAnonymous;
            """;
        var generated = await Generated(host, attribute, "Policy = [\"crew\"]", expected: "LPAD1057", $"{declaration} {types}");

        await generated.Contains("CreateRocket.Request", StringComparison.Ordinal).Should().BeFalse();
        await generated.Contains("DeleteRocket.Request", StringComparison.Ordinal).Should().BeTrue();
    }

    // LPAD1010 can be turned off too, and the server of a nested host is a class without its attributes.
    [Test]
    [Arguments("Controller", "public partial class RocketsController;")]
    [Arguments("GrpcService", "public partial class RocketsService;")]
    public async Task Should_Not_Serve_A_Nested_Host(string host, string declaration)
    {
        var generated = await Generated(host, "public partial class Outer { [Microsoft.AspNetCore.Authorization.Authorize]", "Name = \"NewRocket\"", expected: null, declaration + " }");

        await generated.Contains("CreateRocket.Request", StringComparison.Ordinal).Should().BeFalse();
    }

    // The errors can be turned off, so what they are about is left out of the server as well; an operation beside it stays.
    [Test]
    [Arguments("MinimalApi", "", "AllowAnonymous = true, Policy = [\"crew\"]", true)]
    [Arguments("Controller", "", "AllowAnonymous = true, Roles = [\"crew\"]", true)]
    [Arguments("GrpcService", "", "AllowAnonymous = true, AuthenticationSchemes = [\"Badge\"]", true)]
    [Arguments("GraphQLMutation", "", "AllowAnonymous = true, Policy = [\"crew\"]", true)]
    [Arguments("GraphQLMutation", "", "AuthenticationSchemes = [\"Badge\"]", true)]
    [Arguments("MinimalApi", "[Microsoft.AspNetCore.Authorization.Authorize]", "Name = \"NewRocket\"", false)]
    [Arguments("GraphQLMutation", "[Microsoft.AspNetCore.Authorization.Authorize]", "Name = \"NewRocket\"", false)]
    public async Task Should_Not_Serve_What_It_Cannot_Authorize(string host, string attribute, string settings, bool servesOthers)
    {
        var generated = await Generated(host, attribute, settings, expected: servesOthers ? settings.StartsWith("AllowAnonymous", StringComparison.Ordinal) ? "LPAD1057" : "LPAD1056" : "LPAD1058");

        await generated.Contains("CreateRocket.Request", StringComparison.Ordinal).Should().BeFalse();
        await generated.Contains("DeleteRocket.Request", StringComparison.Ordinal).Should().BeEqualTo(servesOthers);
    }

    // MVC's own authorization filters run for a controller only.
    [Test]
    [Arguments("MinimalApi", "public static partial class RocketsEndpoints;", "LPAD1058")]
    [Arguments("GrpcService", "public partial class RocketsService;", "LPAD1058")]
    [Arguments("GraphQLMutation", "public partial class RocketsMutations;", "LPAD1058")]
    [Arguments("Controller", "public partial class RocketsController;", null)]
    public async Task Should_Report_An_Mvc_Filter_Elsewhere_Than_On_A_Controller(string host, string declaration, string? expected)
    {
        const string filter = """
            public sealed class CrewFilterAttribute : System.Attribute, Microsoft.AspNetCore.Mvc.Filters.IAuthorizationFilter
            {
                public void OnAuthorization(Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext context) { }
            }
            """;
        var generated = await Generated(host, "[CrewFilter]", "Name = \"NewRocket\"", expected, $"{declaration} {filter}");

        await generated.Contains("CreateRocket.Request", StringComparison.Ordinal).Should().BeEqualTo(expected is null);
    }

    // The attributes a transport does read on the host's class are the application's to use.
    [Test]
    [Arguments("Controller", "[Microsoft.AspNetCore.Authorization.Authorize]")]
    [Arguments("GrpcService", "[Microsoft.AspNetCore.Authorization.Authorize]")]
    [Arguments("GraphQLMutation", "[HotChocolate.Authorization.Authorize]")]
    public async Task Should_Accept_An_Attribute_The_Transport_Reads(string host, string attribute)
    {
        var generated = await Generated(host, attribute, "Policy = [\"crew\"]", expected: null);

        await generated.Contains("CreateRocket.Request", StringComparison.Ordinal).Should().BeTrue();
    }

    // What is generated for a host with CreateRocket, by the settings, and DeleteRocket, without any.
    private async Task<string> Generated(string host, string attribute, string settings, string? expected, string? declared = null)
    {
        var contracts = await CompileContracts(Mediator.Keryx, MatrixContracts.For(Mediator.Keryx, dataContracts: true), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var (builder, declaration) = host switch
        {
            "MinimalApi" => (Server(Mediator.Keryx, contracts), "public static partial class RocketsEndpoints;"),
            "Controller" => (Controllers(Mediator.Keryx, contracts), "public partial class RocketsController;"),
            "GrpcService" => (GrpcServer(Mediator.Keryx, contracts), "public partial class RocketsService;"),
            _ => (GraphQLServer(Mediator.Keryx, contracts), "public partial class RocketsMutations;"),
        };
        var result = await builder.AddSources(Host($"{attribute} [Operation<CreateRocket.Request>({settings})] [Operation<DeleteRocket.Request>]", declared ?? declaration)).Build().GenerateAsync(TestContext.CancellationToken);
        await result.Results.Values.SelectMany(r => r.Diagnostics).Where(d => d.Id.StartsWith("LPAD105", StringComparison.Ordinal)).Select(d => d.Id).Should().BeEquivalentTo(expected is null ? [] : new[] { expected });
        return string.Concat(result.FinalCompilation.SyntaxTrees.Where(t => t.FilePath.EndsWith(".g.cs", StringComparison.Ordinal)).Select(t => t.ToString()));
    }

    private static string Host(string operations, string declaration) => $$"""
        #nullable enable
        using Rocket.Surgery.LaunchPad.Api;
        using Sample.Contracts.Rockets;

        namespace Sample.Server
        {
            {{operations}}
            {{declaration}}
        }
        """;
}
