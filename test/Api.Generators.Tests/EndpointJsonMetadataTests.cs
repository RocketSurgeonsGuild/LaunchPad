using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Api.CodeFixes;
using Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;
using Rocket.Surgery.LaunchPad.AspNetCore.Joints;

namespace Api.Generators.Tests;

/// <summary>
///     LPAD1030 for hand-written Minimal API endpoints: the body and response types no JSON context declares. What a running application does with
///     each is in <c>EndpointJsonMetadataTests</c> of <c>test/AspNetCore.Tests</c>.
/// </summary>
public class EndpointJsonMetadataTests() : GeneratorTest()
{
    protected override bool ReportsJsonMetadata => true;

    private const string Usings = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.IO;
        using System.Security.Claims;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Http.HttpResults;
        using Microsoft.AspNetCore.Mvc;
        using Microsoft.AspNetCore.Routing;
        using Microsoft.Extensions.DependencyInjection;
        using Alias = Sample.Server.Settable;

        """;

    private const string Types = Usings + """
        namespace Sample.Server
        {
            public record Status(string State);
            public record Failure(string Reason);
            public record struct Reading(int Value);
            public enum Kind { Sunny, Rainy }
            public class Settable { public string? Name { get; set; } }
            public class Statuses : List<Status>;
            public record Cat(string Name);
            public record Dog(string Name);
            public union Pet(Cat, Dog);
            [System.Text.Json.Serialization.JsonDerivedType(typeof(Circle), "circle")] public record Shape;
            public record Circle(int Radius) : Shape;

            public class Parsed { public int X { get; set; } public static bool TryParse(string? text, out Parsed value) { value = new(); return true; } }
            public class ParsedWithProvider { public int X { get; set; } public static bool TryParse(string? text, IFormatProvider? provider, out ParsedWithProvider value) { value = new(); return true; } }
            public class Bound { public int X { get; set; } public static ValueTask<Bound?> BindAsync(HttpContext context) => new((Bound?)null); }
            public class BoundBase { public static ValueTask<BoundDerived?> BindAsync(HttpContext context, System.Reflection.ParameterInfo parameter) => new((BoundDerived?)null); }
            public class BoundDerived : BoundBase { public int X { get; set; } }

            public interface IClock { DateTimeOffset Now { get; } }
            public class Clock { public DateTimeOffset Now => default; }
            public class Repository(IClock clock) { public string? Name { get; set; } public IClock Current() => clock; }
            public record Store(IClock Clock);
            public record Fetcher(Func<string> Fetch, int Count);
            public class Cache<T> { public T? Last { get; set; } }
            public static class Extensions
            {
                public static IServiceCollection ConfigureSettings<T>(this IServiceCollection services) where T : class => services.AddSingleton<T>();
                public static RouteHandlerBuilder AsText(this RouteHandlerBuilder endpoint) => endpoint;
                public static void MapOpenApi(this WebApplication app) { }
            }

            public class Part { public int Id { get; set; } }
            public class Including { [System.Text.Json.Serialization.JsonInclude] internal Part? Part { get; set; } }
            public interface IBase { Part Part { get; } }
            public interface IDerived : IBase;
            public class Order(IEnumerable<Part> parts) { public IReadOnlyList<Part> Parts { get; } = [.. parts]; }

            public record struct Input([FromQuery] int? Page, [FromBody] Status Body);
            public record Mixed([property: FromBody] Status Body, IClock Clock);
            public class SettableInput { public int Page { get; set; } [FromBody] public Status? Body { get; set; } }
            public record Inferred(int Page, Status Body);
            public record FormInput([FromQuery] Kind Kind, [FromForm] Settable Form);
            public record WithoutBody(int Page, IClock Clock, [FromHeader] string Tag);
        }

        namespace Microsoft.Shop
        {
            public class Brand { public int Id { get; set; } }
            public class Item { public Brand? Brand { get; set; } }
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

    // The endpoints of a library, which has no host of its own to look at.
    private static string Endpoints(string statements, string members = "") => $$"""
        {{Usings}}
        namespace Sample.Server;

        public static class Endpoints
        {
            public static void Map(WebApplication app, IEndpointRouteBuilder group, IClock clock)
            {
                {{statements}}
            }

            {{members}}
        }
        """;

    private async Task<GeneratorTestContextBuilder> Library(params string[] sources) =>
        Server(Mediator.Keryx, await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx)))
           .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
           .WithAnalyzer<EndpointJsonMetadataAnalyzer>()
           .AddReferences(typeof(SystemJsonTextJoint).Assembly, typeof(Rocket.Surgery.LaunchPad.Foundation.JsonConverterTypeInfoResolver).Assembly)
           .AddReferences(typeof(Microsoft.Net.Http.Headers.EntityTagHeaderValue).Assembly)
           .AddSources([Types, .. sources]);

    // The types reported, without their namespaces, in order. The sources have to compile, or an analyzer reads something else than it says.
    private async Task<string> Reported(GeneratorTestContextBuilder project)
    {
        var result = await project.Build().GenerateAsync(TestContext.CancellationToken);
        AssertCompiles(result);
        return string.Join(
            ", ",
            Diagnostics(result)
               .OrderBy(d => d.Location.SourceSpan.Start)
               .Select(d => d.GetMessage().Split(" is r")[0].Replace("Sample.Server.", "").Replace("System.Collections.Generic.", ""))
        );
    }

    private static ImmutableArray<Diagnostic> Diagnostics(GeneratorTestResults result) =>
        [.. result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Where(d => d.Id == "LPAD1030")];

    [Test]
    // What the handler returns: exactly the type ASP.NET Core asks for
    [Arguments("app.MapGet(\"/\", () => new Status(\"ok\"));", "Status")]
    [Arguments("app.MapGet(\"/\", () => Task.FromResult(new Status(\"ok\")));", "Status")]
    [Arguments("app.MapGet(\"/\", async () => { await Task.Yield(); return new Status(\"ok\"); });", "Status")]
    [Arguments("app.MapGet(\"/\", () => ValueTask.FromResult(new Status(\"ok\")));", "Status")]
    [Arguments("app.MapGet(\"/\", Status? () => null);", "Status")]
    [Arguments("app.MapGet(\"/\", Reading? () => null);", "Reading?")]
    [Arguments("app.MapGet(\"/\", bool? () => null);", "bool?")]
    [Arguments("app.MapGet(\"/\", IAsyncEnumerable<Status> () => null!);", "IAsyncEnumerable<Status>")]
    [Arguments("app.MapGet(\"/\", () => new[] { new Status(\"ok\") });", "Status[]")]
    [Arguments("app.MapGet(\"/\", () => new byte[0]);", "byte[]")]
    [Arguments("app.MapGet(\"/\", () => Kind.Sunny);", "Kind")]
    [Arguments("app.MapGet(\"/\", Pet () => new Cat(\"Tom\"));", "Pet")]
    [Arguments("app.MapGet(\"/\", () => new { State = \"ok\" });", "<anonymous type: string State>")]
    [Arguments("app.MapGet(\"/\", Stream () => Stream.Null);", "System.IO.Stream")]
    [Arguments("app.MapGet(\"/\", () => Task.FromResult(new MemoryStream()));", "System.IO.MemoryStream")]
    [Arguments("app.MapGet(\"/\", System.IO.Pipelines.PipeReader () => null!);", "System.IO.Pipelines.PipeReader")]
    [Arguments("app.MapGet(\"/\", () => new BufferedStream(Stream.Null));", "System.IO.BufferedStream")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.Ok(Stream.Null));", "System.IO.Stream")]
    // Typed results name what they write
    [Arguments("app.MapGet(\"/\", () => TypedResults.Ok(new Status(\"ok\")));", "Status")]
    [Arguments("app.MapGet(\"/\", () => Task.FromResult(TypedResults.Created(\"/\", new Status(\"ok\"))));", "Status")]
    [Arguments("app.MapGet(\"/\", async Task<Results<Ok<Status>, NotFound, BadRequest<Failure>>> () => TypedResults.NotFound());", "Status, Failure")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.ServerSentEvents((IAsyncEnumerable<Status>)null!));", "Status")]
    // The body
    [Arguments("app.MapPost(\"/\", (Status status) => \"ok\");", "Status")]
    [Arguments("app.MapPost(\"/{id}\", (int id, IClock clock, Settable settable, CancellationToken token) => \"ok\");", "Settable")]
    [Arguments("app.MapPost(\"/\", (Reading? reading) => \"ok\");", "Reading?")]
    [Arguments("app.MapPost(\"/\", (List<Status> statuses) => \"ok\");", "List<Status>")]
    [Arguments("app.MapPost(\"/\", (Kind[] kinds) => \"ok\");", "Kind[]")]
    [Arguments("app.MapPost(\"/\", ([FromBody] IEnumerable<Status> statuses) => \"ok\");", "IEnumerable<Status>")]
    [Arguments("app.MapPost(\"/\", ([FromBody] Kind kind) => \"ok\");", "Kind")]
    [Arguments("app.MapPost(\"/\", ([FromBody] Clock clock) => \"ok\");", "Clock")]
    [Arguments("app.MapDelete(\"/\", ([FromBody] Status status) => \"ok\");", "Status")]
    [Arguments("app.MapPost(\"/\", ([FromBody] Status status, Settable maybeAService) => \"ok\");", "Status")]
    [Arguments("app.MapPost(\"/\", ([AsParameters] Input input) => \"ok\");", "Status")]
    [Arguments("app.MapPost(\"/\", ([AsParameters] Mixed input) => \"ok\");", "Status")]
    [Arguments("app.MapPost(\"/\", ([AsParameters] SettableInput input) => \"ok\");", "Status")]
    [Arguments("app.MapPost(\"/\", ([AsParameters] Inferred input) => \"ok\");", "Status")]
    // Not registered
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); new List<Settable>().Add(new Settable());", "Settable")]
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); new ServiceCollection().AddSingleton<Cache<Settable>>();", "Settable")]
    // A filter doesn't read the body, and an OpenAPI document describes the response whatever a filter does
    [Arguments("app.MapPost(\"/\", (Status status) => new Failure(\"\")).AddEndpointFilter(async (context, next) => await next(context));", "Status")]
    [Arguments("app.MapOpenApi(); app.MapGet(\"/\", () => new Status(\"ok\")).AddEndpointFilter(async (context, next) => await next(context));", "Status")]
    [Arguments("app.MapGet(\"/\", () => new Status(\"ok\")); app.MapGroup(\"\").AddEndpointFilter(async (context, next) => await next(context));", "Status")]
    // A type is reported once for each endpoint
    [Arguments("app.MapPost(\"/\", (Status status) => status);", "Status")]
    [Arguments("app.MapPost(\"/\", (Status status) => new Failure(status.State));", "Failure, Status")]
    // Only a context says what is in a form that is mapped to an object, which an OpenAPI document needs
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Settable settable) => \"ok\");", "Settable")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Reading? reading, [FromForm] IFormFile file) => \"ok\");", "Reading?")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] List<Kind> kinds) => \"ok\");", "List<Kind>")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Status[] statuses) => \"ok\");", "Status[]")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Bound bound) => \"ok\");", "Bound")]
    [Arguments("app.MapOpenApi(); app.MapMethods(\"/\", [\"POST\"], ([FromForm] Settable settable) => \"ok\");", "Settable")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Settable settable) => new Failure(settable.Name!));", "Failure, Settable")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Settable settable) => settable);", "Settable")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Settable settable) => \"ok\").AddEndpointFilter(async (context, next) => await next(context));", "Settable")]
    // Every way to map an endpoint, on the application and on a group
    [Arguments("app.MapPut(\"/\", (Status status) => \"ok\");", "Status")]
    [Arguments("app.MapPatch(\"/\", (Status status) => \"ok\");", "Status")]
    [Arguments("app.MapDelete(\"/\", () => new Status(\"ok\"));", "Status")]
    [Arguments("app.Map(\"/\", (Status status) => \"ok\");", "Status")]
    [Arguments("app.MapFallback((Status status) => \"ok\");", "Status")]
    [Arguments("app.MapFallback(\"/{*path}\", () => new Status(\"ok\"));", "Status")]
    [Arguments("app.MapMethods(\"/\", [\"GET\"], () => new Status(\"ok\"));", "Status")]
    [Arguments("app.MapMethods(\"/\", [\"POST\", HttpMethods.Put], (Status status) => \"ok\");", "Status")]
    [Arguments("app.MapMethods(\"/\", new[] { \"POST\" }, (Status status) => \"ok\");", "Status")]
    [Arguments("app.MapGroup(\"/a\").MapGroup(\"/b\").MapGet(\"/\", () => new Status(\"ok\"));", "Status")]
    [Arguments("group.MapGet(\"/\", () => new Status(\"ok\")).WithName(\"status\");", "Status")]
    [Arguments("EndpointRouteBuilderExtensions.MapGet(app, \"/\", () => new Status(\"ok\"));", "Status")]
    // A method group, wherever it is declared
    [Arguments("app.MapGet(\"/\", Handler);", "Status")]
    [Arguments("app.MapPost(\"/\", Reader);", "Status")]
    [Arguments("app.MapGet(\"/\", Generic<Status>);", "Status")]
    [Arguments("app.MapGet(\"/\", Local); static Status Local() => new(\"ok\");", "Status")]
    [Arguments("app.MapGet(\"/\", (Delegate)Handler);", "Status")]
    [Arguments("app.MapGet(\"/\", (Func<Status>)( () => new(\"ok\") ));", "Status")]
    public async Task Should_Report(string statements, string types) =>
        await ( await Reported(
                   await Library(
                       Endpoints(statements, "private static Status Handler() => new(\"ok\"); private static string Reader(Status status) => status.State; private static T Generic<T>() where T : class => null!;")
                   )
               ) ).Should().BeEqualTo(types);

    [Test]
    // Works without metadata, or LaunchPad and ASP.NET Core have it
    [Arguments("app.MapGet(\"/\", () => \"ok\");")]
    [Arguments("app.MapGet(\"/\", () => Task.FromResult(\"ok\"));")]
    [Arguments("app.MapGet(\"/\", () => { });")]
    [Arguments("app.MapGet(\"/\", () => Task.CompletedTask);")]
    [Arguments("app.MapGet(\"/\", () => ValueTask.CompletedTask);")]
    [Arguments("app.MapGet(\"/\", () => 1);")]
    [Arguments("app.MapGet(\"/\", () => new List<string>());")]
    [Arguments("app.MapGet(\"/\", () => new Dictionary<string, object>());")]
    [Arguments("app.MapGet(\"/\", () => new ProblemDetails());")]
    [Arguments("app.MapGet(\"/\", () => new HttpValidationProblemDetails());")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.File(new byte[0], \"image/png\"));")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.Stream(Stream.Null));")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.Ok(\"ok\"));")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.ServerSentEvents((IAsyncEnumerable<string>)null!));")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.ServerSentEvents((IAsyncEnumerable<byte[]>)null!));")]
    // The source doesn't say what it writes
    [Arguments("app.MapGet(\"/\", IResult () => TypedResults.Ok(new Status(\"ok\")));")]
    [Arguments("app.MapGet(\"/\", () => Results.Ok(new Status(\"ok\")));")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.Json(new Status(\"ok\")));")]
    [Arguments("app.MapGet(\"/\", object () => new Status(\"ok\"));")]
    [Arguments("app.MapGet(\"/\", dynamic () => new Status(\"ok\"));")]
    [Arguments("Delegate handler = () => new Status(\"ok\"); app.MapGet(\"/\", handler);")]
    [Arguments("Func<Status> handler = () => new Status(\"ok\"); app.MapGet(\"/\", handler);")]
    [Arguments("static void MapAll<T>(WebApplication app) where T : class { app.MapGet(\"/\", T () => null!); app.MapGet(\"/all\", List<T> () => null!); app.MapPost(\"/\", ([FromBody] T value) => \"ok\"); }")]
    // A RequestDelegate writes its response itself
    [Arguments("app.MapGet(\"/\", (HttpContext context) => Task.CompletedTask);")]
    [Arguments("app.Map(\"/a\", branch => branch.Run(context => Task.CompletedTask));")]
    // Read from somewhere else
    [Arguments("app.MapPost(\"/{id}\", (Guid id, string? q, Kind kind, int[] pages, Uri uri, DateOnly day) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (Parsed one, ParsedWithProvider two, Bound three, BoundDerived four) => \"ok\");")]
    // LaunchPad describes what is parsed, and an endpoint maps a form without metadata
    [Arguments("app.MapOpenApi(); app.MapPost(\"/{id}\", ([FromRoute] Kind id, [FromQuery] Kind? kind, [FromQuery] Kind[] kinds, [FromHeader] Parsed tag, [FromQuery] ushort size) => \"ok\");")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Kind kind, [FromForm] Kind? other, [FromForm] Kind?[] kinds, [FromForm] int number, [FromForm] Guid?[] ids, [FromForm] string text, [FromForm] string[] texts) => \"ok\");")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Parsed one, [FromForm] ParsedWithProvider[] two, [FromForm] Uri uri, [FromForm] System.Net.IPAddress address, [FromForm] Microsoft.Extensions.Primitives.StringValues values) => \"ok\");")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] IFormFile file, [FromForm] IFormFileCollection files, [FromForm] List<IFormFile> list, IFormCollection form) => \"ok\");")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([FromForm] Settable settable) => \"ok\").ExcludeFromDescription();")]
    [Arguments("app.MapPost(\"/\", ([FromForm] Settable settable) => \"ok\");")]
    // No document lists an endpoint without an HTTP method
    [Arguments("app.MapOpenApi(); app.Map(\"/\", ([FromForm] Settable settable) => \"ok\");")]
    [Arguments("app.MapOpenApi(); app.MapFallback(([FromForm] Settable settable) => \"ok\");")]
    [Arguments("app.MapOpenApi(); app.Map(\"/\", () => new Status(\"ok\")).AddEndpointFilter(async (context, next) => await next(context));")]
    [Arguments("app.MapPost(\"/\", ([FromQuery] Kind kind, [FromRoute] string id, [FromHeader] string tag) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (IFormFile file, IFormFileCollection files, IFormCollection form) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (HttpContext a, HttpRequest b, HttpResponse c, ClaimsPrincipal d, CancellationToken e, Stream f, System.IO.Pipelines.PipeReader g) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", ([FromBody] Stream body) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", ([FromBody] System.IO.Pipelines.PipeReader body) => \"ok\");")]
    // LaunchPad has the metadata of uploads and files
    [Arguments("app.MapPost(\"/\", ([FromForm] IFormFile[] files) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", ([FromForm] List<IFormFile> files) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (IFormFile[] files) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (List<IFormFile> files) => \"ok\");")]
    [Arguments("app.MapGet(\"/\", IFormFile[] () => []);")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.PhysicalFile(\"/a.png\", \"image/png\"));")]
    [Arguments("app.MapGet(\"/\", Results<FileContentHttpResult, FileStreamHttpResult, NotFound> () => TypedResults.NotFound());")]
    [Arguments("app.MapPost(\"/\", ([AsParameters] WithoutBody input) => \"ok\");")]
    // Services, or what may be one
    [Arguments("app.MapPost(\"/\", ([FromServices] Settable settable) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", ([FromKeyedServices(\"a\")] Settable settable) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (IClock clock) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (Clock clock) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (Repository repository) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (Store store) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (Fetcher fetcher) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (IEnumerable<Status> statuses) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (IServiceProvider services, System.Net.Http.HttpClient client) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); new ServiceCollection().AddSingleton<Settable>();")]
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); new ServiceCollection().AddSingleton(new Sample.Server.Settable());")]
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); new ServiceCollection().AddScoped(typeof(Settable));")]
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); var made = new Settable(); new ServiceCollection().AddSingleton(made);")]
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); new ServiceCollection().AddSingleton(services => services.GetRequiredService<Microsoft.Extensions.Options.IOptions<Settable>>().Value);")]
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); var made = new Settable(); IServiceCollection services = new ServiceCollection(); services.Add(ServiceDescriptor.Singleton(made));")]
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); new ServiceCollection().AddSingleton<Alias>();")]
    [Arguments("app.MapPost(\"/\", (Settable settable) => \"ok\"); new ServiceCollection().ConfigureSettings<Settable>();")]
    [Arguments("app.MapPost(\"/\", (Cache<Status> cache) => \"ok\"); new ServiceCollection().AddSingleton<Cache<Status>>();")]
    [Arguments("app.MapPost(\"/\", (Cache<Status> cache) => \"ok\"); new ServiceCollection().AddSingleton(typeof(Cache<>));")]
    [Arguments("app.MapPost(\"/\", (List<Status> statuses) => \"ok\"); new ServiceCollection().AddSingleton<List<Status>>();")]
    [Arguments("app.MapPost(\"/\", ([AsParameters] Inferred input) => \"ok\"); var made = new Status(\"\"); new ServiceCollection().AddSingleton(made);")]
    // A filter may answer with something else, and nothing here describes the endpoint
    [Arguments("app.MapGet(\"/\", () => new Status(\"ok\")).AddEndpointFilter(async (context, next) => Results.Text(( (Status)( await next(context) )! ).State));")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.Ok(new Status(\"ok\"))).WithName(\"status\").AddEndpointFilter(async (context, next) => await next(context));")]
    [Arguments("app.MapGroup(\"\").AddEndpointFilter(async (context, next) => await next(context)).MapGet(\"/\", () => new Status(\"ok\"));")]
    [Arguments("group.MapGet(\"/\", () => new Status(\"ok\")); app.MapGroup(\"\").AddEndpointFilterFactory((context, next) => next);")]
    [Arguments("var endpoint = app.MapGet(\"/\", () => new Status(\"ok\")); endpoint.AddEndpointFilter(async (context, next) => await next(context));")]
    [Arguments("app.MapGet(\"/\", () => new Status(\"ok\")).AsText();")]
    [Arguments("app.MapOpenApi(); app.MapGet(\"/\", () => new Status(\"ok\")).ExcludeFromDescription().AddEndpointFilter(async (context, next) => await next(context));")]
    // ASP.NET Core has metadata of its own
    [Arguments("app.MapGet(\"/\", IDictionary<string, string[]> () => null!);")]
    [Arguments("app.MapGet(\"/\", () => TypedResults.Ok(new Microsoft.AspNetCore.Authentication.BearerToken.AccessTokenResponse { AccessToken = \"\", ExpiresIn = 1, RefreshToken = \"\" }));")]
    // An endpoint ASP.NET Core can't build for another reason
    [Arguments("app.MapGet(\"/\", (Settable settable) => \"ok\");")]
    [Arguments("app.MapDelete(\"/\", (Settable settable) => \"ok\");")]
    [Arguments("app.MapMethods(\"/\", [\"POST\", \"GET\"], (Settable settable) => \"ok\");")]
    [Arguments("var methods = new[] { \"POST\" }; app.MapMethods(\"/\", methods, (Settable settable) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (Settable one, Status other) => \"ok\");")]
    [Arguments("app.MapPost(\"/\", (IFormFile file, Status status) => \"ok\");")]
    [Arguments("app.MapOpenApi(); app.MapPost(\"/\", ([AsParameters] FormInput input) => \"ok\");")]
    public async Task Should_Not_Report(string statements) => await ( await Reported(await Library(Endpoints(statements))) ).Should().BeEqualTo("");

    [Test]
    [Arguments("Status", "() => new Status(\"ok\")", "")]
    [Arguments("Status", "() => new List<Status>()", "List<Status>")]
    [Arguments("Status", "IAsyncEnumerable<Status> () => null!", "IAsyncEnumerable<Status>")]
    [Arguments("Reading", "Reading? () => null", "Reading?")]
    [Arguments("Reading?", "Reading? () => null", "")]
    [Arguments("System.Collections.Generic.List<Status>", "() => new Status(\"ok\")", "")]
    // What System.Text.Json's source generator reaches from a declared type
    [Arguments("Pet", "() => new Cat(\"Tom\")", "")]
    [Arguments("Shape", "() => new Circle(1)", "")]
    [Arguments("Statuses", "() => new Status(\"ok\")", "")]
    [Arguments("Including", "() => new Part()", "")]
    [Arguments("IDerived", "() => new Part()", "")]
    [Arguments("Order", "IEnumerable<Part> () => []", "")]
    [Arguments("Microsoft.Shop.Item", "() => new Microsoft.Shop.Brand()", "")]
    public async Task Should_Not_Report_What_A_Context_Of_The_Project_Reaches(string declared, string handler, string types) =>
        await ( await Reported(await Library(Endpoints($"app.MapGet(\"/\", {handler});"), Context(declared))) ).Should().BeEqualTo(types);

    // An application's own context is written from the manifests of its references, so a library's endpoints have those types.
    [Test]
    public async Task Should_Not_Report_A_Type_Of_A_Manifest_In_A_Library()
    {
        var contracts = await CompileContracts(
            Mediator.Keryx,
            "[assembly: Rocket.Surgery.LaunchPad.Foundation.JsonContextType(typeof(Sample.Contracts.Launch))] namespace Sample.Contracts { public record Launch(int Id); }",
            typeof(Rocket.Surgery.LaunchPad.Foundation.JsonContextTypeAttribute).Assembly
        );
        GeneratorTestContextBuilder Project(params string[] sources) =>
            Server(Mediator.Keryx, contracts)
               .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
               .WithAnalyzer<EndpointJsonMetadataAnalyzer>()
               .AddReferences(typeof(SystemJsonTextJoint).Assembly, typeof(Rocket.Surgery.LaunchPad.Foundation.JsonConverterTypeInfoResolver).Assembly)
               .AddSources([Types, "[assembly: Rocket.Surgery.LaunchPad.Foundation.JsonContextType(typeof(Sample.Server.Failure))]", .. sources]);

        await ( await Reported(Project(Endpoints("app.MapPost(\"/\", (Sample.Contracts.Launch launch) => new Failure(\"\")); app.MapGet(\"/\", () => new Status(\"\"));"))) ).Should().BeEqualTo("Status");
    }

    [Test]
    [Arguments("build_property.LaunchPadApiRequireJsonContext", "false", "")]
    [Arguments("build_property.LaunchPadAspNetCoreJsonReflection", "true", "")]
    [Arguments("build_property.LaunchPadAspNetCoreJsonReflection", "false", "Status")]
    [Arguments("build_property.LaunchPadAspNetCoreJsonReflection", "", "Status")]
    public async Task Should_Follow_The_Settings_Of_The_Project(string property, string value, string types) =>
        await ( await Reported(( await Library(Endpoints("app.MapGet(\"/\", () => new Status(\"ok\"));")) ).AddGlobalOption(property, value)) ).Should().BeEqualTo(types);

    // Something other than a context may have the metadata.
    [Test]
    [Arguments("new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver();", "")]
    [Arguments("AppContext.SetSwitch(Rocket.Surgery.LaunchPad.AspNetCore.Joints.SystemJsonTextJoint.KeepReflectionSwitch, true);", "")]
    [Arguments("AppContext.SetSwitch(\"Rocket.Surgery.LaunchPad.AspNetCore.KeepJsonReflection\", true);", "")]
    [Arguments("new Rocket.Surgery.LaunchPad.Foundation.JsonConverterTypeInfoResolver().Add<Status>();", "")]
    [Arguments("new Rocket.Surgery.LaunchPad.Foundation.JsonConverterTypeInfoResolver().Add<Failure>();", "Status")]
    public async Task Should_Not_Report_What_Another_Resolver_May_Know(string statement, string types) =>
        await ( await Reported(await Library(Endpoints("app.MapGet(\"/\", () => new Status(\"ok\")); " + statement))) ).Should().BeEqualTo(types);

    [Test]
    [Arguments("json.TypeInfoResolverChain.Add(System.Text.Json.JsonSerializerOptions.Default.TypeInfoResolver!);", "")]
    [Arguments("json.TypeInfoResolver = System.Text.Json.JsonSerializerOptions.Web.TypeInfoResolver;", "")]
    [Arguments("json.TypeInfoResolverChain.Insert(0, context);", "Status")]
    [Arguments("json.TypeInfoResolver = System.Text.Json.Serialization.Metadata.JsonTypeInfoResolver.Combine(context, context);", "Status")]
    [Arguments("Rocket.Surgery.LaunchPad.Foundation.LaunchPadJsonServiceCollectionExtensions.AddJsonTypeInfoResolver(new ServiceCollection(), context);", "Status")]
    [Arguments("Rocket.Surgery.LaunchPad.Foundation.LaunchPadJsonServiceCollectionExtensions.AddJsonTypeInfoResolver(new ServiceCollection(), json.TypeInfoResolver!);", "")]
    [Arguments("ExceptJoint([typeof(Rocket.Surgery.LaunchPad.AspNetCore.Joints.SystemJsonTextJoint)]); static void ExceptJoint(Type[] joints) { }", "")]
    public async Task Should_Read_The_Resolvers_A_Project_Adds(string statement, string types) =>
        await ( await Reported(
                   await Library(
                       Endpoints("app.MapGet(\"/\", () => new Status(\"ok\")); var json = new System.Text.Json.JsonSerializerOptions(); AppJsonContext context = null!; " + statement),
                       Context("Failure")
                   )
               ) ).Should().BeEqualTo(types);

    // Without LaunchPad's ASP.NET Core package nothing takes the reflection resolver out.
    [Test]
    public async Task Should_Not_Report_Without_LaunchPad_AspNetCore()
    {
        var project = Server(Mediator.Keryx, await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx)))
                     .WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview)
                     .WithAnalyzer<EndpointJsonMetadataAnalyzer>()
                     .AddSources(Types, Endpoints("app.MapGet(\"/\", () => new Status(\"ok\"));"));

        await ( await Reported(project) ).Should().BeEqualTo("");
    }

    // A host LaunchPad's joints aren't applied to keeps ASP.NET Core's resolver. A project may have both kinds, as test projects do.
    [Test]
    [Arguments("var app = await WebApplication.CreateBuilder(args).ConfigureDovetail();", "", "Status")]
    [Arguments("var app = WebApplication.CreateBuilder(args).Build();", "", "")]
    [Arguments("var app = WebApplication.Create(args);", "", "")]
    [Arguments("var app = WebApplication.CreateBuilder(args).Build();", "static async Task Other() => await WebApplication.CreateSlimBuilder().ConfigureDovetail();", "")]
    [Arguments("var app = await WebApplication.CreateBuilder(args).ConfigureDovetail();", "static void Other() => WebApplication.CreateSlimBuilder().Build();", "Status")]
    [Arguments("var app = await WebApplication.CreateBuilder(args).ConfigureDovetail(); Other(app);", "static void Other(WebApplication app) => app.MapGet(\"/other\", () => new Failure(\"\"));", "Status, Failure")]
    [Arguments("var app = await WebApplication.CreateBuilder(args).ConfigureDovetail(); Other(app);", "static void Other(WebApplication app) => app.MapGet(\"/other\", () => new Failure(\"\")); static void Plain() => new HostBuilder().Build();", "Status")]
    [Arguments("var app = await WebApplication.CreateBuilder(args).ConfigureDovetail(); Other(app);", "static void Other(WebApplication app) => app.MapGet(\"/other\", () => new Failure(\"\")); static void Plain() => new HostBuilder().Build(); static async Task Joined() => await WebApplication.CreateSlimBuilder().ConfigureDovetail();", "Status, Failure")]
    [Arguments("var app = await Builder().ConfigureDovetail();", "static WebApplicationBuilder Builder() => WebApplication.CreateSlimBuilder(); static void Other() => Builder().Build();", "Status")]
    public async Task Should_Only_Report_A_Host_The_Joints_Are_Applied_To(string start, string members, string types)
    {
        var project = await Library(
            $$"""
            {{Usings}}
            using Microsoft.Extensions.Hosting;
            using Sample.Server;
            using static Program2;
            {{start}}
            app.MapGet("/", () => new Status("ok"));
            app.Run();

            internal static class Program2
            {
                {{members.Replace("static ", "internal static ")}}
            }

            internal static class Joints
            {
                public static Task<WebApplication> ConfigureDovetail(this WebApplicationBuilder builder) => Task.FromResult(builder.Build());
            }
            """
        );
        var library = ( await project.Build().GenerateAsync(TestContext.CancellationToken) ).FinalCompilation;
        var application = library.WithOptions(library.Options.WithOutputKind(OutputKind.ConsoleApplication));
        await application.GetDiagnostics(TestContext.CancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        var reported = await application.WithAnalyzers([new EndpointJsonMetadataAnalyzer()]).GetAnalyzerDiagnosticsAsync(TestContext.CancellationToken);

        await string.Join(", ", reported.OrderBy(d => d.Location.SourceSpan.Start).Select(d => d.Properties["type"]!.Replace("global::Sample.Server.", ""))).Should().BeEqualTo(types);
    }

    // Each test of a class may build a host of its own from a builder they share.
    [Test]
    public async Task Should_Not_Report_A_Plain_Host_Beside_One_With_The_Joints() =>
        await ( await Reported(
                   await Library(
                       $$"""
                       {{Usings}}
                       namespace Sample.Server;

                       public class Tests
                       {
                           private static WebApplicationBuilder Builder() => WebApplication.CreateSlimBuilder();
                           private static Task<WebApplication> ConfigureDovetail(WebApplicationBuilder builder) => Task.FromResult(builder.Build());
                           public void Plain() { var app = Builder().Build(); app.MapGet("/", () => new Status("ok")); }
                           public async Task Joined() { var app = await ConfigureDovetail(Builder()); app.MapGet("/", () => new Failure("")); }
                       }
                       """
                   )
               ) ).Should().BeEqualTo("Failure");

    [Test]
    public async Task Should_Say_What_Fails_And_What_To_Do()
    {
        var project = await Library(
            Endpoints(
                """
                app.MapGet("/status", () => new Status("ok"));
                app.MapGet("/ok", () => TypedResults.Ok(new Status("ok")));
                app.MapPost("/status", (Status status) => "ok");
                app.MapGet("/method", Handler);
                app.MapGet("/anonymous", () => new { State = "ok" });
                app.MapGet("/private", () => new Hidden("ok"));
                app.MapGet("/stream", Stream () => Stream.Null);
                app.MapOpenApi();
                app.MapPost("/form", ([FromForm] Settable settable) => "ok");
                app.MapGet("/filtered", () => new Status("ok")).AddEndpointFilter(async (context, next) => await next(context));
                """,
                "private static Status Handler() => new(\"ok\"); private record Hidden(string State);"
            )
        );
        var result = await project.Build().GenerateAsync(TestContext.CancellationToken);
        AssertCompiles(result);

        await VerifyDiagnostics(result);
    }

    [Test]
    public async Task Should_Fix_By_Adding_The_Type_To_The_Context_Of_The_Project()
    {
        var project = await Library(Endpoints("app.MapGet(\"/\", Reading? () => null);"), Context("Failure"));
        var result = await project.WithCodeFix<AddJsonSerializableCodeFix>().Build().GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    [Test]
    public async Task Should_Fix_All_By_Creating_One_Context_With_Every_Missing_Type()
    {
        var project = await Library(Endpoints("app.MapPost(\"/\", (Status status) => new List<Failure>()); app.MapGet(\"/\", () => new { State = \"ok\" }); app.MapGet(\"/stream\", Stream () => Stream.Null);"));
        var result = await project.WithCodeFix<AddJsonSerializableCodeFix>().Build().GenerateAsync(TestContext.CancellationToken);

        await VerifyFixAll<AddJsonSerializableCodeFix>(result, FixAllScope.Project);
    }
}
