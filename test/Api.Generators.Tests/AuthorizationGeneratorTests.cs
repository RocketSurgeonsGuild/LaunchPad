using Microsoft.CodeAnalysis;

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

    // What says who may call and isn't ASP.NET Core's [Authorize]. A controller reads all of it. A gRPC service reads what is metadata of its
    // endpoints, and no MVC filter. A Minimal API host's class and a type extension of HotChocolate are nothing to ASP.NET Core.
    [Test]
    [MatrixDataSource]
    public async Task Should_Report_A_Restriction_The_Transport_Never_Reads(
        [Matrix("MinimalApi", "Controller", "GrpcService", "GrpcProtoService", "GraphQLMutation")] string host,
        [Matrix(
            "Microsoft.AspNetCore.Mvc.TypeFilter(typeof(CrewFilter))",
            "Microsoft.AspNetCore.Mvc.ServiceFilter<CrewFilter>",
            "Microsoft.AspNetCore.Mvc.ValidateAntiForgeryToken",
            "Permission",
            "CrewAction",
            "CrewAsyncAction",
            "CrewResource",
            "CrewAsyncResource",
            "Microsoft.AspNetCore.Routing.Host(\"*:9090\")",
            "Scope",
            "ScopeOrAppPermission",
            "Badge",
            "Microsoft.AspNetCore.Authorization.AllowAnonymous"
        )]
        string attribute
    )
    {
        var isMetadata = attribute is "Scope" or "ScopeOrAppPermission" or "Badge" || attribute.StartsWith("Microsoft.AspNetCore.Routing", StringComparison.Ordinal) || attribute.StartsWith("Microsoft.AspNetCore.Authorization", StringComparison.Ordinal);
        var isRead = host switch
        {
            "Controller" => true,
            "GrpcService" or "GrpcProtoService" => isMetadata,
            _ => false,
        };
        var generated = await Generated(host, $"[{attribute}]", "Summary = \"Creates a rocket\"", isRead ? null : "LPAD1058", types: Restrictions);

        await Serves(generated, "CreateRocket").Should().BeEqualTo(isRead);
        await Serves(generated, "DeleteRocket").Should().BeEqualTo(isRead);
    }

    // They don't decide who may call: some are filters to MVC only, and a limit on the size of a request is metadata of a gRPC endpoint too.
    [Test]
    [MatrixDataSource]
    public async Task Should_Accept_An_Attribute_That_Restricts_No_Caller(
        [Matrix("MinimalApi", "Controller", "GrpcService", "GrpcProtoService", "GraphQLMutation")] string host,
        [Matrix(
            "Microsoft.AspNetCore.Mvc.RequestSizeLimit(1000)",
            "Microsoft.AspNetCore.Mvc.DisableRequestSizeLimit",
            "Microsoft.AspNetCore.Mvc.RequestFormLimits",
            "Microsoft.AspNetCore.Mvc.ResponseCache(NoStore = true)",
            "Microsoft.AspNetCore.Mvc.Consumes(\"application/json\")",
            "Microsoft.AspNetCore.Mvc.Produces(\"application/json\")",
            "Harmless",
            "System.ComponentModel.Description(\"Rockets\")"
        )]
        string attribute
    )
    {
        var generated = await Generated(host, $"[{attribute}]", "Summary = \"Creates a rocket\"", expected: null, types: Restrictions);

        await Serves(generated, "CreateRocket").Should().BeTrue();
    }

    // They put a directive in a GraphQL schema for a gateway to enforce, and do nothing anywhere else.
    [Test]
    [MatrixDataSource]
    public async Task Should_Report_What_Only_A_GraphQL_Schema_Has(
        [Matrix("MinimalApi", "Controller", "GrpcService", "GrpcProtoService", "GraphQLMutation")] string host,
        [Matrix("Authenticated", "Policy(\"crew\")", "RequiresScopes(\"launch\")")] string attribute
    )
    {
        const string composite = """
            } namespace HotChocolate.Types.Composite {
            public sealed class AuthenticatedAttribute : System.Attribute;
            public sealed class PolicyAttribute(params string[] policies) : System.Attribute;
            public sealed class RequiresScopesAttribute(params string[] scopes) : System.Attribute;
            """;
        var isRead = host == "GraphQLMutation";
        var generated = await Generated(host, $"[HotChocolate.Types.Composite.{attribute}]", "Summary = \"Creates a rocket\"", isRead ? null : "LPAD1058", types: isRead ? "" : composite);

        await Serves(generated, "CreateRocket").Should().BeEqualTo(isRead);
    }

    [Test]
    public async Task Should_Accept_The_Filter_That_Reports_Versions()
    {
        const string versioning = """
            } namespace Asp.Versioning {
            public sealed class ReportApiVersionsAttribute : Microsoft.AspNetCore.Mvc.Filters.ActionFilterAttribute;
            """;
        var generated = await Generated("MinimalApi", "[Asp.Versioning.ReportApiVersions]", "Summary = \"Creates a rocket\"", expected: null, types: versioning);

        await Serves(generated, "CreateRocket").Should().BeTrue();
    }

    // [Host] isn't inherited, so ASP.NET Core doesn't see it on the host. [Authorize] is.
    [Test]
    [MatrixDataSource]
    public async Task Should_Report_An_Attribute_The_Host_Does_Not_Inherit(
        [Matrix("RocketsController", "RocketsService")] string name,
        [Matrix("", "[Microsoft.AspNetCore.Routing.Host(\"admin.test\")]")] string attribute,
        [Matrix("Microsoft.AspNetCore.Routing.Host(\"admin.test\")", "Microsoft.AspNetCore.Authorization.Authorize")] string inherited
    )
    {
        var isServed = attribute.Length > 0 || inherited.EndsWith("Authorize", StringComparison.Ordinal);
        var isController = name == "RocketsController";
        var generated = await Generated(
            isController ? "Controller" : "GrpcService",
            attribute,
            "Summary = \"Creates a rocket\"",
            isServed ? null : "LPAD1058",
            $"public partial class {name} : RocketsBase;",
            $"[{inherited}] public abstract class RocketsBase{( isController ? " : Microsoft.AspNetCore.Mvc.ControllerBase" : "" )};"
        );

        await Serves(generated, "CreateRocket").Should().BeEqualTo(isServed);
    }

    // The generators can't tell what an attribute is that another generator writes, or that there is one; an analyzer runs after them all.
    [Test]
    [Arguments("[Crew]", "public static partial class RocketsEndpoints;")]
    [Arguments("[Night]", "public static partial class RocketsEndpoints; public sealed class NightAttribute : CrewAttribute;")]
    [Arguments("", "public static partial class GuardedEndpoints;")]
    public async Task Should_Report_An_Attribute_Another_Generator_Writes(string attribute, string declaration)
    {
        var contracts = await CompileContracts(Mediator.Keryx, MatrixContracts.For(Mediator.Keryx, dataContracts: true), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var result = await Server(Mediator.Keryx, contracts)
                          .WithGenerator<CrewAttributesGenerator>()
                          .AddSources(Host($"{attribute} [Operation<CreateRocket.Request>]", declaration))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.FinalDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error && d.Id.StartsWith("CS", StringComparison.Ordinal)).Should().BeEmpty();
        await result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id).Should().BeEquivalentTo(["LPAD1058"]);
    }

    // What the generators see they report themselves.
    [Test]
    public async Task Should_Report_An_Attribute_Once()
    {
        var contracts = await CompileContracts(Mediator.Keryx, MatrixContracts.For(Mediator.Keryx, dataContracts: true), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var result = await Server(Mediator.Keryx, contracts)
                          .AddSources(Host("[Microsoft.AspNetCore.Authorization.Authorize] [Operation<CreateRocket.Request>]", "public static partial class RocketsEndpoints;"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id).Should().Contain("LPAD1058");
        await result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Should().BeEmpty();
    }

    private const string Restrictions = """
        public sealed class CrewFilter : Microsoft.AspNetCore.Mvc.Filters.IAuthorizationFilter
        {
            public void OnAuthorization(Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext context) { }
        }
        public sealed class PermissionAttribute() : Microsoft.AspNetCore.Mvc.TypeFilterAttribute(typeof(CrewFilter));
        public sealed class CrewActionAttribute : System.Attribute, Microsoft.AspNetCore.Mvc.Filters.IActionFilter
        {
            public void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context) { }
            public void OnActionExecuted(Microsoft.AspNetCore.Mvc.Filters.ActionExecutedContext context) { }
        }
        public sealed class CrewAsyncActionAttribute : System.Attribute, Microsoft.AspNetCore.Mvc.Filters.IAsyncActionFilter
        {
            public System.Threading.Tasks.Task OnActionExecutionAsync(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context, Microsoft.AspNetCore.Mvc.Filters.ActionExecutionDelegate next) => next();
        }
        public sealed class CrewResourceAttribute : System.Attribute, Microsoft.AspNetCore.Mvc.Filters.IResourceFilter
        {
            public void OnResourceExecuting(Microsoft.AspNetCore.Mvc.Filters.ResourceExecutingContext context) { }
            public void OnResourceExecuted(Microsoft.AspNetCore.Mvc.Filters.ResourceExecutedContext context) { }
        }
        public sealed class CrewAsyncResourceAttribute : System.Attribute, Microsoft.AspNetCore.Mvc.Filters.IAsyncResourceFilter
        {
            public System.Threading.Tasks.Task OnResourceExecutionAsync(Microsoft.AspNetCore.Mvc.Filters.ResourceExecutingContext context, Microsoft.AspNetCore.Mvc.Filters.ResourceExecutionDelegate next) => next();
        }
        public sealed class BadgeAttribute : System.Attribute, Microsoft.AspNetCore.Authorization.IAuthorizationRequirementData
        {
            public System.Collections.Generic.IEnumerable<Microsoft.AspNetCore.Authorization.IAuthorizationRequirement> GetRequirements() => [];
        }
        public sealed class HarmlessAttribute : System.Attribute, Microsoft.AspNetCore.Mvc.Filters.IFilterMetadata;
        public sealed class ScopeAttribute : System.Attribute, Microsoft.Identity.Web.IAuthRequiredScopeMetadata;
        public sealed class ScopeOrAppPermissionAttribute : System.Attribute, Microsoft.Identity.Web.IAuthRequiredScopeOrAppPermissionMetadata;
        } namespace Microsoft.Identity.Web { public interface IAuthRequiredScopeMetadata; public interface IAuthRequiredScopeOrAppPermissionMetadata;
        """;

    // The hook is a method only the generated code calls, so ASP.NET Core sees no attribute of it. A handler the application maps itself is its own.
    [Test]
    [Arguments("static partial void ConfigureCreateRocket(Microsoft.AspNetCore.Builder.IEndpointConventionBuilder endpoint) { }", "LPAD1058")]
    [Arguments("public static string Handler() => \"\";", null)]
    public async Task Should_Report_An_Attribute_On_A_Hook(string method, string? expected)
    {
        var generated = await Generated(
            "MinimalApi",
            "",
            "Name = \"NewRocket\"",
            expected,
            $"public static partial class RocketsEndpoints {{ [Microsoft.AspNetCore.Authorization.Authorize(\"crew\")] {method} }}"
        );

        await Serves(generated, "CreateRocket").Should().BeEqualTo(expected is null);
    }

    // Read as a setting that isn't there, each would serve the operation at another address than the one that was written, which a rule in front
    // of the application may not cover.
    [Test]
    [MatrixDataSource]
    public async Task Should_Not_Serve_An_Operation_At_Another_Address(
        [Matrix("MinimalApi", "Controller")] string host,
        [Matrix("Route = Missing.Route", "Route = \"admin/\" + Missing.Route", "Verb = Missing.Verb", "Version = Missing.Version")] string settings
    )
    {
        var generated = await Generated(host, "", settings, expected: "LPAD1059");

        await Serves(generated, "CreateRocket").Should().BeFalse();
        await Serves(generated, "DeleteRocket").Should().BeTrue();
    }

    [Test]
    [Arguments("MinimalApi", "[OperationHost(Group = Missing.Group)]")]
    [Arguments("MinimalApi", "[OperationHost(RoutePrefix = Missing.Prefix + \"/x\")]")]
    [Arguments("MinimalApi", "[OperationHost(Version = Missing.Version)]")]
    [Arguments("MinimalApi", "[OperationHost(Version = \"2.0\", VersionInQueryString = Missing.InQueryString)]")]
    [Arguments("Controller", "[OperationHost(Group = Missing.Group)]")]
    [Arguments("Controller", "[OperationHost(RoutePrefix = Missing.Prefix)]")]
    [Arguments("Controller", "[OperationHost(Version = Missing.Version)]")]
    [Arguments("Controller", "[Microsoft.AspNetCore.Mvc.Route(Missing.Route)]")]
    [Arguments("Controller", "[Microsoft.AspNetCore.Mvc.Route(\"rockets\")] [Microsoft.AspNetCore.Mvc.Route(Missing.Route)]")]
    [Arguments("GrpcService", "[OperationHost(Group = Missing.Group)]")]
    public async Task Should_Not_Serve_A_Host_At_Another_Address(string host, string attribute)
    {
        var generated = await Generated(host, attribute, "Name = \"NewRocket\"", expected: "LPAD1059");

        await Serves(generated, "CreateRocket").Should().BeFalse();
        await Serves(generated, "DeleteRocket").Should().BeFalse();
    }

    // The name is a field of the schema or an rpc of the service, which another one may be matched to.
    [Test]
    [Arguments("GraphQLMutation", "LPAD1059")]
    [Arguments("GrpcProtoService", "LPAD1059")]
    [Arguments("MinimalApi", null)]
    public async Task Should_Not_Serve_An_Operation_By_Another_Name(string host, string? expected)
    {
        var generated = await Generated(host, "", "Name = Missing.Name", expected);

        await Serves(generated, "DeleteRocket").Should().BeTrue();
        if (host != "GrpcProtoService") await Serves(generated, "CreateRocket").Should().BeEqualTo(expected is null);
    }

    // The application compiles, so without the error nothing would say that the server is mapped elsewhere.
    [Test]
    public async Task Should_Report_An_Address_Another_Generator_Writes()
    {
        var contracts = await CompileContracts(Mediator.Keryx, MatrixContracts.For(Mediator.Keryx, dataContracts: true), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var result = await Server(Mediator.Keryx, contracts)
                          .WithGenerator<AddressesGenerator>()
                          .AddSources(Host("[OperationHost(Group = Addresses.Group)] [Operation<CreateRocket.Request>]", "public static partial class RocketsEndpoints;"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.FinalDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error && d.Id.StartsWith("CS", StringComparison.Ordinal)).Should().BeEmpty();
        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id).Should().Contain("LPAD1059");
    }

    // [ApiOperation] on a request of the server's own project, unless the operation says it itself.
    [Test]
    [Arguments("Path = Missing.Path", "", "LPAD1059")]
    [Arguments("Verb = Missing.Verb", "", "LPAD1059")]
    [Arguments("Path = Missing.Path, Verb = Missing.Verb", "(Route = \"new\", Verb = \"POST\")", null)]
    [Arguments("Summary = Missing.Summary", "", null)]
    public async Task Should_Read_The_Address_On_A_Request(string settings, string operation, string? expected)
    {
        var generated = await Generated(
            "MinimalApi",
            $"[Operation<LandRocket>{operation}]",
            "Name = \"NewRocket\"",
            expected,
            $"public static partial class RocketsEndpoints; [ApiOperation({settings})] public sealed record LandRocket(string Name) : global::Keryx.IRequest<string>;"
        );

        await generated.Contains("global::Sample.Server.LandRocket", StringComparison.Ordinal).Should().BeEqualTo(expected is null);
        await Serves(generated, "CreateRocket").Should().BeTrue();
    }

    // A transport that has no such address ignores the setting anyway, as LPAD1021 says.
    [Test]
    [Arguments("GraphQLMutation", "[OperationHost(RoutePrefix = Missing.Prefix)]")]
    [Arguments("GrpcService", "[OperationHost(RoutePrefix = Missing.Prefix)]")]
    public async Task Should_Not_Read_An_Address_The_Transport_Does_Not_Have(string host, string attribute)
    {
        var generated = await Generated(host, attribute, "Name = \"NewRocket\"", expected: null);

        await Serves(generated, "CreateRocket").Should().BeTrue();
    }

    // Only a scheme on its own leaves it to the default policy to say who may call.
    [Test]
    [MatrixDataSource]
    public async Task Should_Keep_The_Default_Policy_Of_An_Operation_With_Only_A_Scheme(
        [Matrix("MinimalApi", "Controller", "GrpcService", "GrpcProtoService")] string host,
        [Matrix("AuthenticationSchemes = [\"Badge\"]", "AuthenticationSchemes = [\"Badge\"], Roles = [\"pilot\"]", "AuthenticationSchemes = [\"Badge\"], Policy = [\"crew\"]", "Roles = [\"pilot\"]", "AllowAnonymous = true")] string settings
    )
    {
        var generated = await Generated(host, "", settings, expected: null);

        await generated.Contains("ApiDefaultPolicy", StringComparison.Ordinal).Should().BeEqualTo(settings == "AuthenticationSchemes = [\"Badge\"]");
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

    // A proto-first service names the message of the .proto, which its mapping turns into the request.
    private static bool Serves(string generated, string operation) =>
        generated.Contains($"{operation}.Request", StringComparison.Ordinal) || generated.Contains($"{operation}Request", StringComparison.Ordinal);

    // What is generated for a host with CreateRocket, by the settings, and DeleteRocket, without any.
    private async Task<string> Generated(string host, string attribute, string settings, string? expected, string? declared = null, string types = "")
    {
        var contracts = await CompileContracts(Mediator.Keryx, MatrixContracts.For(Mediator.Keryx, dataContracts: true), typeof(System.Runtime.Serialization.DataContractAttribute).Assembly);
        var (builder, declaration) = host switch
        {
            "MinimalApi" => (Server(Mediator.Keryx, contracts), "public static partial class RocketsEndpoints;"),
            "Controller" => (Controllers(Mediator.Keryx, contracts), "public partial class RocketsController;"),
            "GrpcService" => (GrpcServer(Mediator.Keryx, contracts), "public partial class RocketsService;"),
            "GrpcProtoService" => (ProtoGrpcServer(Mediator.Keryx, contracts).AddSources(ProtoFirst.RocketsProto, ProtoFirst.RocketsMappings), "public partial class RocketsService : Sample.Protos.Rockets.RocketsBase;"),
            _ => (GraphQLServer(Mediator.Keryx, contracts), "public partial class RocketsMutations;"),
        };
        var result = await builder.AddSources(Host($"{attribute} [Operation<CreateRocket.Request>({settings})] [Operation<DeleteRocket.Request>]", $"{declared ?? declaration} {types}")).Build().GenerateAsync(TestContext.CancellationToken);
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

/// <summary>Writes a constant that no other generator can see.</summary>
public sealed class AddressesGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        context.RegisterSourceOutput(context.CompilationProvider, static (output, _) => output.AddSource("Addresses.g.cs", "namespace Sample.Server { public static class Addresses { public const string Group = \"secret\"; } }"));
}

/// <summary>Writes an attribute class, and one on a host, that no other generator can see.</summary>
public sealed class CrewAttributesGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        context.RegisterSourceOutput(
            context.CompilationProvider,
            static (output, _) => output.AddSource(
                "Attributes.g.cs",
                """
                namespace Sample.Server
                {
                    public class CrewAttribute : Microsoft.AspNetCore.Authorization.AuthorizeAttribute;
                    [Microsoft.AspNetCore.Authorization.Authorize]
                    public static partial class GuardedEndpoints;
                }
                """
            )
        );
}
