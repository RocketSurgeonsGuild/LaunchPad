using System.Net;
using System.Text.Json.Nodes;

using Grpc.Core;
using Grpc.Net.Client;

using Keryx;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;
using ProtoBuf.Grpc.Server;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;

namespace Validation.Transports.Tests;

/// <summary>
///     A request that breaks a rule never reaches its handler, wherever the rule is declared. Where its response has no case for the
///     failures the mediator throws them, and each transport answers that as the validation failure it is.
/// </summary>
public class InvalidRequestTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    [MatrixDataSource]
    public async Task Should_Answer_An_Invalid_Http_Request_With_422([Matrix("minimal", "controller")] string host, [Matrix("rename", "fuel", "paint", "scrap")] string operation)
    {
        await using var app = await Start();

        using var response = await app.GetTestClient().PostAsJsonAsync(new Uri($"api/{host}/{operation}", UriKind.Relative), new { name = "" }, Cancellation);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>(Cancellation);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        await response.Content.Headers.ContentType!.MediaType.Should().BeEqualTo("application/problem+json");
        await problem!["errors"]!.ToJsonString().Should().Contain("Name");
        await Handlers(app).Should().BeEqualTo(0);
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Answer_A_Valid_Http_Request([Matrix("minimal", "controller")] string host, [Matrix("rename", "fuel", "paint", "scrap")] string operation)
    {
        await using var app = await Start();

        using var response = await app.GetTestClient().PostAsJsonAsync(new Uri($"api/{host}/{operation}", UriKind.Relative), new { name = "Falcon" }, Cancellation);

        await response.IsSuccessStatusCode.Should().BeTrue();
        await Handlers(app).Should().BeEqualTo(1);
    }

    [Test]
    [Arguments("rename")]
    [Arguments("fuel")]
    [Arguments("paint")]
    [Arguments("scrap")]
    public async Task Should_Answer_An_Invalid_Grpc_Call_With_Invalid_Argument(string operation)
    {
        await using var app = await Start();
        using var channel = GrpcChannel.ForAddress(app.GetTestServer().BaseAddress, new() { HttpHandler = app.GetTestServer().CreateHandler() });
        var service = channel.CreateGrpcService<ICraftsServiceContract>();

        var exception = await Assert.That(() => Send("")).Throws<RpcException>();

        await exception!.StatusCode.Should().BeEqualTo(StatusCode.InvalidArgument);
        await exception.Trailers.Any(x => x.Key == "validation-failures-bin").Should().BeTrue();
        await Handlers(app).Should().BeEqualTo(0);

        await Send("Falcon");
        await Handlers(app).Should().BeEqualTo(1);

        Task Send(string name)
        {
            var context = new CallContext(new CallOptions(cancellationToken: Cancellation));
            return operation switch
            {
                "rename" => service.RenameCraft(new(name), context).AsTask(),
                "fuel" => service.FuelCraft(new(name), context).AsTask(),
                "paint" => service.PaintCraft(new(name), context).AsTask(),
                "scrap" => service.ScrapCraft(new(name), context).AsTask(),
                _ => throw new ArgumentOutOfRangeException(nameof(operation)),
            };
        }
    }

    [Test]
    [Arguments("renameCraft")]
    [Arguments("fuelCraft")]
    [Arguments("paintCraft")]
    [Arguments("scrapCraft")]
    public async Task Should_Answer_An_Invalid_GraphQL_Operation_With_A_Validation_Error(string field)
    {
        await using var app = await Start();

        var error = ( await Send("") )["errors"]!.AsArray().Single()!;

        await error["extensions"]!["code"]!.GetValue<string>().Should().BeEqualTo("BAD_USER_INPUT");
        await error["extensions"]!["errors"]!["Name"]!.AsArray().Count.Should().BeEqualTo(1);
        await Handlers(app).Should().BeEqualTo(0);

        await ( await Send("Falcon") )["errors"].Should().BeNull();
        await Handlers(app).Should().BeEqualTo(1);

        async Task<JsonObject> Send(string name)
        {
            var query = $$"""mutation { {{field}}(request: { name: "{{name}}" }) { name } }""";
            using var response = await app.GetTestClient().PostAsJsonAsync(new Uri("graphql", UriKind.Relative), new { query }, Cancellation);
            return ( await response.Content.ReadFromJsonAsync<JsonObject>(Cancellation) )!;
        }
    }

    [Test]
    public async Task Should_Throw_For_A_Validator_The_Application_Registers_Itself()
    {
        await using var app = await Start();
        await using var scope = app.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        await Assert.That(async () => await sender.Send(new WeighCraft.Request(""), Cancellation)).Throws<ValidationFailedException>();
        await Handlers(app).Should().BeEqualTo(0);

        await sender.Send(new WeighCraft.Request("Falcon"), Cancellation);
        await Handlers(app).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Answer_With_The_Case_Of_A_Union_That_May_Be_Null()
    {
        await using var app = await Start();
        await using var scope = app.Services.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var result = await sender.Send(new CheckCraft.Request(""), Cancellation);

        await ( result!.Value.Value is UnprocessableEntity ).Should().BeTrue();
        await Handlers(app).Should().BeEqualTo(0);
    }

    private static int Handlers(WebApplication app) => app.Services.GetRequiredService<Handled>().Count;

    internal static async Task<WebApplication> Start(Action<IServiceCollection>? configure = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Logging.SetMinimumLevel(LogLevel.Critical);
        builder.Services.AddSingleton<Handled>();
        builder.Services.AddSingleton<IValidator<WeighCraft.Request>, WeighCraftValidator>();
        builder.Services.AddJsonTypeInfoResolver(CraftsJsonContext.Default).AddJsonTypeInfoResolver(FlightsJsonContext.Default).AddJsonTypeInfoResolver(CargoJsonContext.Default);
        builder.Services.AddHybridCache();
        builder.Services.AddControllers().AddApplicationPart(typeof(CraftsController).Assembly);
        builder.Services.AddCodeFirstGrpc();
        builder.Services.AddGraphQLServer().AddQueryType<Query>().AddMutationType().AddCraftsMutations().AddFlightsMutations().AddCargoMutations();
        configure?.Invoke(builder.Services);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.UseExceptionHandler();
        app.MapCraftsEndpoints();
        app.MapFlightsEndpoints();
        app.MapControllers();
        app.MapCraftsService();
        app.MapCargoEndpoints();
        app.MapCargoService();
        app.MapGrpcService<ProtoCargoService>();
        app.MapGraphQL();
        app.MapOpenApi();
        await app.StartAsync(Cancellation);
        return app;
    }

    public sealed class Query
    {
        public string Ping => "pong";
    }
}
