using System.Net.WebSockets;
using System.Reflection;
using System.Text.Json;

using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Infrastructure;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.Foundation.Joints;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.AspNetCore;
using Rocket.Surgery.LaunchPad.Validation.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.Validation.AspNetCore.Rivets;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Validation.AspNetCore.Tests;

public class ValidationProblemDetailsJointTests
{
    [Test]
    public async Task Is_Exported_As_An_Application_Joint_That_Runs_After_The_Problem_Details_Joint()
    {
        var export = ValidationExports.Joints().Single(x => x.Joint is ValidationProblemDetailsJoint);

        await export.HostType.Should().BeEqualTo(DovetailHostType.Undefined);
        var x = await export.Dependencies.Should().HaveSingleItem();
        await x.Direction.Should().BeEqualTo(DependencyDirection.DependsOn);
        await x.Type.Should().BeEqualTo(typeof(ProblemDetailsJoint));
        await typeof(ValidationProblemDetailsJoint).GetCustomAttribute<DovetailCategoryAttribute>()!.Category.ToString().Should().BeEqualTo(DovetailCategory.Application);
    }

    [Test]
    public async Task Maps_A_Validation_Failure_To_422_And_Keeps_The_Previous_Status_Codes()
    {
        var services = new ServiceCollection();
        services.AddExceptionHandler(options => options.StatusCodeSelector = _ => StatusCodes.Status404NotFound);
        new ValidationProblemDetailsJoint().Register(await Context(), services);
        using var provider = services.BuildServiceProvider();

        var selector = await provider.GetRequiredService<IOptions<ExceptionHandlerOptions>>().Value.StatusCodeSelector.Should().NotBeNull();

        await selector(await Failures.Exception(new Probe { Name = "", })).Should().BeEqualTo(StatusCodes.Status422UnprocessableEntity);
        await selector(new InvalidOperationException()).Should().BeEqualTo(StatusCodes.Status404NotFound);
    }

    [Test]
    public async Task Registers_The_Problem_Details_Writer_Once()
    {
        var services = new ServiceCollection();
        var joint = new ValidationProblemDetailsJoint();
        joint.Register(await Context(), services);
        joint.Register(await Context(), services);

        await services
             .Count(d => d.ServiceType == typeof(IProblemDetailsWriter) && d.ImplementationType == typeof(ValidationProblemDetailsJoint.ValidationFailedProblemDetailsWriter))
             .Should()
             .BeEqualTo(1);
    }

    // The answers below are those of an application that left OpenAPI out.
    [Test]
    public async Task Is_Tested_Without_OpenApi()
    {
        var dependencies = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Validation.AspNetCore.Tests.deps.json"));

        await dependencies.Should().Contain("Rocket.Surgery.LaunchPad.Validation.AspNetCore/");
        await dependencies.Should().NotContain("OpenApi");
    }

    // A stream has no response to answer with: its request's failures are thrown when the first item is asked for, while the result is
    // written, where no filter reaches. The exception handler answers them, with this joint's writer ahead of ASP.NET Core's own.
    [Test]
    public async Task Answers_A_Stream_That_Throws_Before_Its_First_Item_With_The_Failures()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddValidationAspNetCoreTestsValidators();
        var context = await Context();
        new ProblemDetailsJoint().Register(context, builder.Services);
        new SystemTextJsonJoint().Register(context, builder.Services);
        new SystemJsonTextJoint().Register(context, builder.Services);
        new ValidationProblemDetailsJoint().Register(context, builder.Services);
        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.MapGet("/rockets/{name}", (string name, IValidator<Probe> validator) => new StreamResult(Names(name, validator)));
        await app.StartAsync();
        using var client = app.GetTestClient();

        using var accepted = await client.GetAsync(new Uri("/rockets/Falcon", UriKind.Relative));
        await accepted.IsSuccessStatusCode.Should().BeTrue();
        await ( await accepted.Content.ReadAsStringAsync() ).Should().BeEqualTo("Falcon\n");

        using var rejected = await client.GetAsync(new Uri("/rockets/x", UriKind.Relative));
        await rejected.StatusCode.Should().BeEqualTo(System.Net.HttpStatusCode.UnprocessableEntity);
        await rejected.Content.Headers.ContentType!.MediaType.Should().BeEqualTo("application/problem+json");
        using var document = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync());
        await document.RootElement.GetProperty("errors").GetProperty("Name").EnumerateArray().Select(x => x.GetProperty("code").GetString()).Should()
                      .BeEquivalentTo(["MinLength", "Matches"], CollectionOrdering.Matching);

        static async IAsyncEnumerable<string> Names(string name, IValidator<Probe> validator)
        {
            ( await validator.ValidateAsync(new() { Name = name, }) ).ThrowIfInvalid();
            yield return name;
        }
    }

    // Writes a stream as the generated servers do: the content type first, then each item as it comes.
    private sealed class StreamResult(IAsyncEnumerable<string> items) : IResult
    {
        public async Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.ContentType = "application/x-ndjson";
            await foreach (var item in items)
            {
                await httpContext.Response.WriteAsync(item + "\n");
                await httpContext.Response.Body.FlushAsync();
            }
        }
    }

    // The errors by the path of their member, each with its code and the values of its message's placeholders; the warning is among the notices.
    [Test]
    public async Task Answers_A_Controller_With_The_Failures_Grouped_By_Path()
    {
        var notices = ValidationNotices.Begin();
        var context = new ExceptionContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()), [])
        {
            Exception = await Failures.Exception(new Probe { Name = "x", Stages = [new(0), new(5),], Crew = 12, }),
        };

        new ValidationProblemDetailsJoint.ValidationFailedExceptionFilter().OnException(context);

        await context.ExceptionHandled.Should().BeTrue();
        var details = await Assert.That(( await Assert.That(context.Result).IsTypeOf<UnprocessableEntityObjectResult>() )!.Value).IsTypeOf<ValidationFailedProblemDetails>();
        await details!.Status.Should().BeEqualTo(StatusCodes.Status422UnprocessableEntity);
        await details.Errors.Keys.Should().BeEquivalentTo(["Name", "Stages[0].Thrust"], CollectionOrdering.Matching);
        await details.Errors["Name"].Select(x => x.Code).Should().BeEquivalentTo(["MinLength", "Matches"], CollectionOrdering.Matching);
        await details.Errors["Name"][0].Message.Should().BeEqualTo("Name must be at least 3 characters long");
        await details.Errors["Name"][0].Arguments["Min"].Should().BeEqualTo("3");
        // what the client sent is not sent back
        await details.Errors["Name"][0].Arguments.Keys.Should().BeEquivalentTo(["Name", "Min"]);
        await notices.ToList().Select(x => x.Path + ":" + x.Code + ":" + x.Severity).Should().BeEquivalentTo(["Crew:LessThanOrEqualTo:Warning"]);
    }

    // The writer serializes through the HTTP JSON options' JSON contexts: LaunchPad takes ASP.NET Core's reflection resolver out of them.
    [Test]
    public async Task Writes_The_Failures_Through_The_Json_Contexts()
    {
        var services = new ServiceCollection().AddLogging();
        var context = await Context();
        new SystemTextJsonJoint().Register(context, services);
        new SystemJsonTextJoint().Register(context, services);
        new ValidationProblemDetailsJoint().Register(context, services);
        using var provider = services.BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = provider, };
        using var body = new MemoryStream();
        httpContext.Response.Body = body;

        await new ValidationProblemDetailsJoint.ValidationFailedProblemDetailsWriter().WriteAsync(
            new() { HttpContext = httpContext, Exception = await Failures.Exception(new Probe { Name = "", }), ProblemDetails = new() { Instance = "/rockets", }, }
        );

        using var document = JsonDocument.Parse(body.ToArray());
        await httpContext.Response.StatusCode.Should().BeEqualTo(StatusCodes.Status422UnprocessableEntity);
        await document.RootElement.GetProperty("instance").GetString().Should().BeEqualTo("/rockets");
        var first = document.RootElement.GetProperty("errors").GetProperty("Name")[0];
        await first.GetProperty("message").GetString().Should().BeEqualTo("Name must not be empty");
        await first.GetProperty("code").GetString().Should().BeEqualTo("NotEmpty");
        await first.GetProperty("arguments").GetProperty("Name").GetString().Should().BeEqualTo("Name");
    }

    [Test]
    public async Task Leaves_Other_Exceptions_To_The_Other_Filters()
    {
        var context = new ExceptionContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()), [])
        {
            Exception = new InvalidOperationException(),
        };

        new ValidationProblemDetailsJoint.ValidationFailedExceptionFilter().OnException(context);

        await context.ExceptionHandled.Should().BeFalse();
        await context.Result.Should().BeNull();
    }

    // A request that is accepted with a warning: the response is the handler's, and the warning travels in a header.
    [Test]
    public async Task Sends_The_Warnings_Of_An_Accepted_Request_In_A_Header()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddValidationAspNetCoreTestsValidators();
        new ValidationProblemDetailsJoint().Register(await Context(), builder.Services);
        await using var app = builder.Build();
        app.MapGet(
            "/rockets/{crew:int}",
            async (int crew, IValidator<Probe> validator, ValidationNotices notices) =>
            {
                notices.Add(( await validator.ValidateAsync(new() { Crew = crew, }) ).ThrowIfInvalid());
                return TypedResults.Ok();
            }
        );
        await app.StartAsync();
        using var client = app.GetTestClient();

        using var quiet = await client.GetAsync(new Uri("/rockets/3", UriKind.Relative));
        await quiet.Headers.Contains(ValidationNoticesStartupFilter.HeaderName).Should().BeFalse();

        using var warned = await client.GetAsync(new Uri("/rockets/12", UriKind.Relative));
        await warned.IsSuccessStatusCode.Should().BeTrue();
        using var notices = JsonDocument.Parse(warned.Headers.GetValues(ValidationNoticesStartupFilter.HeaderName).Single());
        await notices.RootElement[0].GetProperty("path").GetString().Should().BeEqualTo("Crew");
        await notices.RootElement[0].GetProperty("code").GetString().Should().BeEqualTo("LessThanOrEqualTo");
        await notices.RootElement[0].GetProperty("severity").GetString().Should().BeEqualTo("Warning");
        await notices.RootElement[0].GetProperty("arguments").GetProperty("Other").GetString().Should().BeEqualTo("7");
    }

    // A hub's calls all run in the request that opened the connection, whose header went out before the first of them.
    [Test]
    public async Task Gathers_No_Warnings_Once_The_Response_Has_Begun()
    {
        var builder = WebApplication.CreateSlimBuilder();
        new ValidationProblemDetailsJoint().Register(await Context(), builder.Services);
        await using var app = builder.Build();
        app.UseWebSockets();
        var gathered = new TaskCompletionSource<int>();
        app.Map(
            "/socket",
            async context =>
            {
                using var socket = await context.WebSockets.AcceptWebSocketAsync();
                ValidationNotices.Current!.Add(new([new("Crew", "Many", "", ValidationSeverity.Warning)]));
                gathered.SetResult(ValidationNotices.Current.ToList().Count);
            }
        );
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();
        using var client = new ClientWebSocket();

        await client.ConnectAsync(new UriBuilder(app.Urls.Single()) { Scheme = "ws", Path = "/socket" }.Uri, TestContext.Current!.Execution.CancellationToken);

        await ( await gathered.Task ).Should().BeEqualTo(0);
    }

    private static async Task<IDovetailContext> Context() =>
        await DovetailContext.FromAsync(DovetailContextBuilder.Create([], new Dictionary<object, object>(), []));
}

[Validate]
public sealed record Stage([property: GreaterThan(0d)] double Thrust);

[Validate]
public sealed class Probe
{
    [NotEmpty]
    [MinLength(3)]
    [Matches("^[A-Z]")]
    public string? Name { get; set; } = "Falcon";

    [ValidateNested]
    public IReadOnlyList<Stage> Stages { get; set; } = [];

    [LessThanOrEqualTo(7, Severity = ValidationSeverity.Warning)]
    public int Crew { get; set; }
}

internal static class Failures
{
    public static async Task<ValidationFailedException> Exception(Probe rocket)
    {
        await using var services = new ServiceCollection().AddValidationAspNetCoreTestsValidators().BuildServiceProvider(true);
        await using var scope = services.CreateAsyncScope();
        return new(await scope.ServiceProvider.GetRequiredService<IValidator<Probe>>().ValidateAsync(rocket));
    }
}
