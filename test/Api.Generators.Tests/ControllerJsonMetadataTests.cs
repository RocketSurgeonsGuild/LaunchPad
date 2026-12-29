using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Api.CodeFixes;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Controllers;
using Rocket.Surgery.LaunchPad.AspNetCore.Joints;

namespace Api.Generators.Tests;

/// <summary>
///     LPAD1055: the body and response types of a hand-written controller's actions that no JSON context declares. Which of them make an OpenAPI
///     document answer 500 was measured with a running application, one document for each action.
/// </summary>
public class ControllerJsonMetadataTests() : GeneratorTest()
{
    protected override bool ReportsJsonMetadata => true;

    private const string Usings = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.IO;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Http.HttpResults;
        using Microsoft.AspNetCore.Mvc;
        using Microsoft.Extensions.DependencyInjection;

        """;

    private const string Types = """
        #nullable enable
        using System.Collections.Generic;
        using Microsoft.AspNetCore.Http;

        namespace Sample.Server
        {
            public record Forecast(int Temperature);
            public record Failure(string Reason);
            public record struct Reading(int Value);
            public enum Kind { Sunny, Rainy }
            public class Settable { public string? Name { get; set; } }
            public class GetOnly(int value) { public int Value => value; }
            public class Forecasts : List<Forecast>;
            public class Bound { [Microsoft.AspNetCore.Mvc.FromRoute] public int Id { get; set; } public string? Name { get; set; } }
            public class Upload { public string? Title { get; set; } public IFormFile? File { get; set; } public List<IFormFile>? Others { get; set; } }
            public class Attachments { public string? Title { get; set; } public HashSet<IFormFile>? Files { get; set; } }
            public class Parsed { public int X { get; set; } public static bool TryParse(string? s, out Parsed value) { value = new(); return true; } }
            [System.ComponentModel.TypeConverter(typeof(System.ComponentModel.StringConverter))] public class Converted { public int X { get; set; } }
            public interface IClock { System.DateTimeOffset Now { get; } }
            public class Clock { public System.DateTimeOffset Now => default; }
            public class Repository(IClock clock) { public string? Name { get; set; } public IClock Current() => clock; }
            public class Worker : Microsoft.Extensions.Hosting.BackgroundService
            {
                public Forecast? Latest { get; set; }
                protected override System.Threading.Tasks.Task ExecuteAsync(System.Threading.CancellationToken stoppingToken) => System.Threading.Tasks.Task.CompletedTask;
            }
            public class FailureResponse() : Microsoft.AspNetCore.Mvc.ProducesResponseTypeAttribute(typeof(Failure), 400);
        }
        """;

    // A context of the project, as an abstract class: the System.Text.Json source generator, which would write its members, doesn't run here.
    private static string Context(params string[] types) => $$"""
        namespace Sample.Server
        {
        {{string.Join("\n", types.Select(t => $"    [System.Text.Json.Serialization.JsonSerializable(typeof({t}))]"))}}
            public abstract partial class AppJsonContext : System.Text.Json.Serialization.JsonSerializerContext
            {
                protected AppJsonContext() : base(null) { }
            }
        }
        """;

    private static string Controller(string action, string attributes = "[ApiController, Route(\"[controller]\")]") => $$"""
        {{Usings}}
        namespace Sample.Server;

        {{attributes}}
        public class WeatherController : ControllerBase
        {
            {{action}}
        }
        """;

    private async Task<GeneratorTestContextBuilder> Application(params string[] sources) =>
        Controllers(Mediator.Keryx, await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx)))
           .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
           .WithAnalyzer<ControllerJsonMetadataAnalyzer>()
           .AddReferences(typeof(SystemJsonTextJoint).Assembly, typeof(Rocket.Surgery.LaunchPad.Foundation.JsonConverterTypeInfoResolver).Assembly)
           .AddSources([Types, .. sources]);

    // The types reported, without their namespaces, in order. The sources have to compile, or an analyzer reads something else than it says.
    private async Task<string> Reported(GeneratorTestContextBuilder application)
    {
        var result = await application.Build().GenerateAsync(TestContext.CancellationToken);
        AssertCompiles(result);
        return string.Join(
            ", ",
            Diagnostics(result)
               .OrderBy(d => d.Location.SourceSpan.Start)
               .Select(d => d.Properties["type"]!.Replace("global::", "").Replace("Sample.Server.", "").Replace("System.Collections.Generic.", ""))
               .Distinct()
        );
    }

    private static ImmutableArray<Diagnostic> Diagnostics(GeneratorTestResults result) =>
        [.. result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Where(d => d.Id == "LPAD1055")];

    [Test]
    // What the action returns, through every wrapper; the exact type needs metadata, not only its items
    [Arguments("[HttpGet] public Forecast Get() => new(1);", "Forecast")]
    [Arguments("[HttpGet] public Task<Forecast> Get() => Task.FromResult(new Forecast(1));", "Forecast")]
    [Arguments("[HttpGet] public ActionResult<Forecast> Get() => new Forecast(1);", "Forecast")]
    [Arguments("[HttpGet] public ValueTask<ActionResult<Forecast>> Get() => new(new Forecast(1));", "Forecast")]
    [Arguments("[HttpGet] public IEnumerable<Forecast> Get() => [];", "IEnumerable<Forecast>")]
    [Arguments("[HttpGet] public IAsyncEnumerable<Forecast> Get() => throw new Exception();", "IAsyncEnumerable<Forecast>")]
    [Arguments("[HttpGet] public Reading? Get() => null;", "Reading")]
    [Arguments("[HttpGet] public byte[] Get() => [];", "byte[]")]
    // A media type that isn't JSON doesn't keep the type out of the document
    [Arguments("[HttpGet, Produces(\"text/csv\")] public Forecast Get() => new(1);", "Forecast")]
    // What an attribute says it answers
    [Arguments("[HttpGet, ProducesResponseType(typeof(Forecast), 200)] public IActionResult Get() => Ok();", "Forecast")]
    [Arguments("[HttpGet, ProducesResponseType<Failure>(404)] public IActionResult Get() => Ok();", "Failure")]
    [Arguments("[HttpGet, ProducesResponseType(404, Type = typeof(Failure))] public IActionResult Get() => Ok();", "Failure")]
    [Arguments("[HttpGet, Produces(typeof(Forecast))] public IActionResult Get() => Ok();", "Forecast")]
    [Arguments("[HttpGet, ProducesDefaultResponseType(typeof(Failure))] public IActionResult Get() => Ok();", "Failure")]
    [Arguments("[HttpGet, ProducesErrorResponseType(typeof(Failure)), ProducesResponseType(404)] public IActionResult Get() => Ok();", "Failure")]
    [Arguments("[HttpGet, ProducesErrorResponseType(typeof(Failure)), ProducesDefaultResponseType] public IActionResult Get() => Ok();", "Failure")]
    // A 200 or 201 without a type is what the action returns
    [Arguments("[HttpGet, ProducesResponseType(200), ProducesResponseType(404)] public ActionResult<Forecast> Get() => new Forecast(1);", "Forecast")]
    [Arguments("[HttpPost, ProducesResponseType(typeof(void), 201)] public ActionResult<Forecast> Post() => new Forecast(1);", "Forecast")]
    // Typed results describe themselves
    [Arguments("[HttpGet] public Ok<Forecast> Get() => TypedResults.Ok(new Forecast(1));", "Forecast")]
    [Arguments("[HttpGet, ProducesResponseType(404)] public Ok<Forecast> Get() => TypedResults.Ok(new Forecast(1));", "Forecast")]
    [Arguments("[HttpGet] public Task<Results<Created<Forecast>, NotFound, BadRequest<Failure>>> Get() => throw new Exception();", "Forecast, Failure")]
    // The body: the parameter that says so, or the only one that can be nothing else
    [Arguments("[HttpPost] public IActionResult Post([FromBody] Forecast forecast) => Ok();", "Forecast")]
    [Arguments("[HttpPost] public IActionResult Post([FromBody] Kind kind) => Ok();", "Kind")]
    [Arguments("[HttpPost] public IActionResult Post([FromBody] Bound bound) => Ok();", "Bound")]
    [Arguments("[HttpPost] public IActionResult Post([FromBody] Clock clock) => Ok();", "Clock")]
    [Arguments("[HttpPost] public IActionResult Post(Forecast forecast) => Ok();", "Forecast")]
    [Arguments("[HttpPut(\"{id}\")] public IActionResult Put(int id, [FromQuery] string q, Settable settable, IClock clock, CancellationToken token) => Ok();", "Settable")]
    [Arguments("[HttpPost] public IActionResult Post(GetOnly value) => Ok();", "GetOnly")]
    [Arguments("[HttpPost] public IActionResult Post(Forecast[] forecasts) => Ok();", "Forecast[]")]
    [Arguments("[HttpPost] public IActionResult Post(Forecasts forecasts) => Ok();", "Forecasts")]
    [Arguments("[HttpPost] public ActionResult<Failure> Post(Forecast forecast) => new Failure(\"\");", "Failure, Forecast")]
    // A stream, a collection of uploads or a result LaunchPad has no metadata for
    [Arguments("[HttpGet] public BufferedStream Get() => new(Stream.Null);", "System.IO.BufferedStream")]
    [Arguments("[HttpPost] public IActionResult Post(HashSet<IFormFile> files) => Ok();", "HashSet<Microsoft.AspNetCore.Http.IFormFile>")]
    [Arguments("[HttpPost] public IActionResult Post([FromForm] Attachments form) => Ok();", "HashSet<Microsoft.AspNetCore.Http.IFormFile>")]
    [Arguments("[HttpGet, ProducesResponseType(typeof(IActionResult), 200)] public IActionResult Get() => Ok();", "Microsoft.AspNetCore.Mvc.IActionResult")]
    [Arguments("[HttpGet, ProducesResponseType<JsonResult>(200)] public IActionResult Get() => Ok();", "Microsoft.AspNetCore.Mvc.JsonResult")]
    public async Task Should_Report(string action, string types) => await ( await Reported(await Application(Controller(action))) ).Should().BeEqualTo(types);

    [Test]
    // Nothing says what it answers
    [Arguments("[HttpGet] public IActionResult Get() => Ok(new Forecast(1));")]
    [Arguments("[HttpGet] public Task<ActionResult> Get() => Task.FromResult<ActionResult>(Ok(new Forecast(1)));")]
    [Arguments("[HttpGet] public IResult Get() => TypedResults.Ok(new Forecast(1));")]
    [Arguments("[HttpGet] public JsonHttpResult<Forecast> Get() => TypedResults.Json(new Forecast(1));")]
    [Arguments("[HttpGet] public object Get() => new Forecast(1);")]
    [Arguments("[HttpGet] public dynamic Get() => new Forecast(1);")]
    [Arguments("[HttpGet] public void Get() { }")]
    [Arguments("[HttpGet] public Task Get() => Task.CompletedTask;")]
    // Files and other results that aren't JSON
    [Arguments("[HttpGet] public FileResult Get() => File(Array.Empty<byte>(), \"image/png\");")]
    [Arguments("[HttpGet] public Stream Get() => Stream.Null;")]
    [Arguments("[HttpGet, ProducesResponseType(typeof(FileContentResult), 200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IFormFile file) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IFormFileCollection files) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IFormCollection form) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IFormFile[] files) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(List<IFormFile> files) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IList<IFormFile> files) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(ICollection<IFormFile> files) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IEnumerable<IFormFile> files) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IReadOnlyList<IFormFile> files) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IReadOnlyCollection<IFormFile> files) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post([FromForm] Upload upload) => Ok();")]
    [Arguments("[HttpGet] public MemoryStream Get() => new();")]
    [Arguments("[HttpGet] public ActionResult<Stream> Get() => Stream.Null;")]
    [Arguments("[HttpGet, ProducesResponseType<FileStream>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<System.IO.Pipelines.PipeReader>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<IFormFile>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<FileResult>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<FileStreamResult>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<PhysicalFileResult>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<VirtualFileResult>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<FileContentHttpResult>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<FileStreamHttpResult>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<PhysicalFileHttpResult>(200)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesResponseType<VirtualFileHttpResult>(200)] public IActionResult Get() => Ok();")]
    // LaunchPad and ASP.NET Core declare these
    [Arguments("[HttpGet] public ActionResult<List<string>> Get() => new List<string>();")]
    [Arguments("[HttpGet] public int? Get() => 1;")]
    [Arguments("[HttpGet, ProducesResponseType<ProblemDetails>(404), ProducesResponseType<HttpValidationProblemDetails>(422)] public IActionResult Get() => Ok();")]
    // The attributes say something else than what the action returns
    [Arguments("[HttpGet, ProducesResponseType(404)] public ActionResult<Forecast> Get() => new Forecast(1);")]
    [Arguments("[HttpGet, ProducesResponseType(typeof(string), 200)] public ActionResult<Forecast> Get() => new Forecast(1);")]
    [Arguments("[HttpGet, ProducesResponseType<string>(200)] public Ok<Forecast> Get() => TypedResults.Ok(new Forecast(1));")]
    [Arguments("[HttpGet, ProducesErrorResponseType(typeof(Failure)), ProducesResponseType(500)] public IActionResult Get() => Ok();")]
    [Arguments("[HttpGet, ProducesErrorResponseType(typeof(Failure))] public string Get() => \"\";")]
    // Only the running application knows what these say
    [Arguments("[HttpGet, FailureResponse] public ActionResult<Forecast> Get() => new Forecast(1);")]
    [Arguments("[HttpPut, ApiConventionMethod(typeof(DefaultApiConventions), nameof(DefaultApiConventions.Put))] public ActionResult<Forecast> Put() => new Forecast(1);")]
    // Not read from the body, or maybe a service
    [Arguments("[HttpPost] public IActionResult Post([FromForm] Settable settable) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post([FromServices] Settable settable) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post([FromKeyedServices(\"a\")] Settable settable) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post([FromQuery] Settable settable) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IClock clock) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(Clock clock) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(Repository repository) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(Worker worker) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(IEnumerable<IClock> clocks) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(Bound bound) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(Parsed parsed) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(Converted converted) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(HttpRequest request, CancellationToken token) => Ok();")]
    [Arguments("[HttpPost] public IActionResult Post(Settable one, Forecast other) => Ok();")]
    [Arguments("[HttpGet] public IActionResult Get(Settable settable) => Ok();")]
    // Not an action a document lists
    [Arguments("[NonAction, HttpGet] public Forecast Get() => new(1);")]
    [Arguments("[HttpGet, ApiExplorerSettings(IgnoreApi = true)] public Forecast Get() => new(1);")]
    [Arguments("[HttpGet] public static Forecast Get() => new(1);")]
    [Arguments("[HttpGet] internal Forecast Get() => new(1);")]
    [Arguments("public Forecast Get() => new(1);")]
    public async Task Should_Not_Report(string action) => await ( await Reported(await Application(Controller(action))) ).Should().BeEqualTo("");

    [Test]
    [Arguments("[Route(\"weather\")]", "")]
    [Arguments("[Route(\"weather\"), ApiExplorerSettings(GroupName = \"weather\")]", "Forecast")]
    [Arguments("[ApiController, Route(\"weather\"), ApiExplorerSettings(IgnoreApi = true)]", "")]
    [Arguments("[ApiController, Route(\"weather\"), NonController]", "")]
    [Arguments("[ApiController, Route(\"weather\"), ProducesResponseType<Failure>(404)]", "Failure")]
    [Arguments("[ApiController, Route(\"weather\"), Produces(typeof(Failure))]", "Failure")]
    public async Task Should_Read_The_Attributes_Of_The_Controller(string attributes, string types) =>
        await ( await Reported(await Application(Controller("[HttpGet] public Forecast Get() => new(1);", attributes))) ).Should().BeEqualTo(types);

    [Test]
    public async Task Should_Let_The_Attribute_Of_The_Action_Win() =>
        await ( await Reported(await Application(Controller("[HttpGet, ProducesResponseType<string>(404)] public IActionResult Get() => Ok();", "[ApiController, Route(\"weather\"), ProducesResponseType<Failure>(404)]"))) )
             .Should()
             .BeEqualTo("");

    // The type argument that makes the difference is on the derived controller; the base class is no controller, and neither is an internal class.
    [Test]
    public async Task Should_Report_Inherited_Actions_On_The_Controller_That_Closes_Them()
    {
        var application = await Application(
            $$"""
            {{Usings}}
            namespace Sample.Server;

            [ApiController, Route("[controller]")]
            public abstract class CrudController<T> : ControllerBase where T : class
            {
                [HttpGet] public virtual ActionResult<T> Get() => NotFound();
                [HttpPost] public IActionResult Post([FromBody] T value) => Ok();
            }

            public class WeatherController : CrudController<Forecast>;
            public class FailuresController : CrudController<Failure>
            {
                public override ActionResult<Failure> Get() => NotFound();
            }
            internal class HiddenController : CrudController<Settable>;
            """
        );
        var result = await application.Build().GenerateAsync(TestContext.CancellationToken);
        AssertCompiles(result);

        await VerifyDiagnostics(result);
    }

    [Test]
    public async Task Should_Report_A_Type_Once_For_Each_Controller()
    {
        var application = await Application(
            $$"""
            {{Usings}}
            namespace Sample.Server;

            [ApiController, Route("[controller]")]
            public class WeatherController : ControllerBase
            {
                [HttpGet] public ActionResult<Forecast> Get() => new Forecast(1);
                [HttpPost] public ActionResult<Forecast> Post(Forecast forecast) => forecast;
            }

            public class MoreWeatherController : WeatherController
            {
                [HttpPut] public ActionResult<Forecast> Put(Forecast forecast) => forecast;
            }
            """
        );
        var result = await application.Build().GenerateAsync(TestContext.CancellationToken);

        await Diagnostics(result).Length.Should().BeEqualTo(2);
    }

    [Test]
    [Arguments("Forecast", "[HttpGet] public Forecast Get() => new(1);", "")]
    [Arguments("System.Collections.Generic.IEnumerable<Forecast>", "[HttpGet] public Forecast Get() => new(1);", "")]
    [Arguments("Forecast", "[HttpGet] public IEnumerable<Forecast> Get() => [];", "IEnumerable<Forecast>")]
    public async Task Should_Not_Report_A_Type_A_Context_Of_The_Project_Reaches(string declared, string action, string types) =>
        await ( await Reported(await Application(Controller(action), Context(declared))) ).Should().BeEqualTo(types);

    [Test]
    public async Task Should_Not_Report_A_Type_The_Context_Of_A_Referenced_Assembly_Declares()
    {
        var contracts = await CompileContracts(
            Mediator.Keryx,
            "namespace Sample.Contracts { public record Launch(int Id); }\n" + Context("Sample.Contracts.Launch"),
            typeof(System.Text.Json.Serialization.JsonSerializerContext).Assembly
        );
        var application = Controllers(Mediator.Keryx, contracts)
                         .WithAnalyzer<ControllerJsonMetadataAnalyzer>()
                         .AddReferences(typeof(SystemJsonTextJoint).Assembly)
                         .AddSources(Types, Controller("[HttpGet] public ActionResult<Sample.Contracts.Launch> Get() => NotFound();"));

        await ( await Reported(application) ).Should().BeEqualTo("");
    }

    [Test]
    [Arguments("build_property.LaunchPadApiRequireJsonContext", "false", "")]
    [Arguments("build_property.LaunchPadAspNetCoreJsonReflection", "true", "")]
    [Arguments("build_property.LaunchPadAspNetCoreJsonReflection", "false", "Forecast")]
    [Arguments("build_property.LaunchPadAspNetCoreJsonReflection", "", "Forecast")]
    public async Task Should_Follow_The_Settings_Of_The_Project(string property, string value, string types) =>
        await ( await Reported(( await Application(Controller("[HttpGet] public Forecast Get() => new(1);")) ).AddGlobalOption(property, value)) ).Should().BeEqualTo(types);

    // Without LaunchPad's ASP.NET Core package nothing takes the reflection resolver out.
    [Test]
    public async Task Should_Not_Report_Without_LaunchPad_AspNetCore()
    {
        var application = Controllers(Mediator.Keryx, await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx)))
                         .WithAnalyzer<ControllerJsonMetadataAnalyzer>()
                         .AddSources(Types, Controller("[HttpGet] public Forecast Get() => new(1);"));

        await ( await Reported(application) ).Should().BeEqualTo("");
    }

    // The generated half of an operation host has its types from the contracts' contexts; a hand-written action beside it is still read.
    [Test]
    public async Task Should_Not_Report_A_Generated_Controller()
    {
        var application = await Application(
            $$"""
            {{Usings}}
            using Rocket.Surgery.LaunchPad.Api;
            using Sample.Contracts.Rockets;

            namespace Sample.Server;

            [OperationHost, Operation<GetRocket.Request>]
            public partial class RocketsController
            {
                [HttpGet("weather")] public Forecast Weather() => new(1);
            }
            """
        );

        await ( await Reported(application) ).Should().BeEqualTo("Forecast");
    }

    // LPAD1030's fix: onto the context of the project, or onto a new one beside the controller.
    [Test]
    public async Task Should_Fix_By_Adding_The_Type_To_The_Context_Of_The_Project()
    {
        var application = await Application(Controller("[HttpGet] public IEnumerable<Forecast> Get() => [];"), Context("Failure"));
        var result = await application.WithCodeFix<AddJsonSerializableCodeFix>().Build().GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    [Test]
    public async Task Should_Fix_All_By_Creating_One_Context_With_Every_Missing_Type()
    {
        var application = await Application(Controller("[HttpPost, ProducesResponseType<Failure>(409), ProducesResponseType(200)] public ActionResult<IEnumerable<Forecast>> Post(Settable settable) => NoContent();"));
        var result = await application.WithCodeFix<AddJsonSerializableCodeFix>().Build().GenerateAsync(TestContext.CancellationToken);

        await VerifyFixAll<AddJsonSerializableCodeFix>(result, FixAllScope.Project);
    }
}
