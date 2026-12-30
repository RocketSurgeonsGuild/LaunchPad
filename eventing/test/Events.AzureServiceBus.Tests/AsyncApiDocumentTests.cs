using System.Text.Json.Nodes;
using Bielu.AspNetCore.AsyncApi.Services;
using ByteBard.AsyncAPI;
using ByteBard.AsyncAPI.Models;
using Events.AsyncApi.Tests;
using Events.AzureServiceBus.Tests.Broker;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     The AsyncAPI document of an application says which topics it sends to, and what a service that reads them finds on a message. It needs
///     neither the database nor the namespace.
/// </summary>
public class AsyncApiDocumentTests
{
    private const string Nowhere = "Endpoint=sb://nowhere.invalid;SharedAccessKeyName=none;SharedAccessKey=none";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // RocketLaunched is on both hosts: a topic for other services and a stream for the application's own clients.
    [Test]
    public async Task Should_Describe_The_Topics_Of_A_Web_Application()
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production", ApplicationName = "Launch.Control" });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        AddSettings(builder.Services);
        await using var app = await builder.ConfigureDovetail(Cancellation);
        app.MapLaunchStream();
        await app.StartAsync(Cancellation);

        var document = await app.GetTestClient().GetStringAsync(new Uri("/asyncapi/internal.json", UriKind.Relative), Cancellation);

        await AsyncApiSchema.Errors(document).Should().BeEmpty();
        await VerifyJson(document);
    }

    // A worker serves nothing, so whoever wants its document asks for it in the process.
    [Test]
    public async Task Should_Describe_The_Topics_Of_A_Worker()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new() { EnvironmentName = "Production", ApplicationName = "Launch.Control" });
        AddSettings(builder.Services);
        using var host = await builder.ConfigureDovetail(Cancellation);

        var model = await host.Services.GetRequiredKeyedService<IAsyncApiDocumentProvider>("internal").GetAsyncApiDocumentAsync(Cancellation);
        var text = model.SerializeAsJson(AsyncApiVersion.AsyncApi3_0);

        await AsyncApiSchema.Errors(text).Should().BeEmpty();
        var document = JsonNode.Parse(text)!;
        await document["servers"]!.AsObject().Select(static z => $"{z.Key} {z.Value!["host"]} {z.Value["protocol"]}").Should().BeEquivalentTo(["amqp {namespace}.servicebus.windows.net amqp"]);
        await document["channels"]!.AsObject().Select(static z => z.Value!["address"]!.GetValue<string>())
                                   .Should().BeEquivalentTo(["RocketLaunched", "countdown.held", "RocketsRetired", "MissionOutcome", "CrewAssigned"]);
        await document["operations"]!.AsObject().Select(static z => $"{z.Key} {z.Value!["action"]}")
                                     .Should().BeEquivalentTo(
                                          [
                                              "LaunchEvents.send.RocketLaunched send", "LaunchEvents.send.countdown.held send", "LaunchEvents.send.RocketsRetired send",
                                              "LaunchEvents.send.MissionOutcome send", "LaunchEvents.send.CrewAssigned send",
                                              "LaunchReceipts.receive.RocketLaunched receive",
                                              "LaunchReceipts.receive.countdown.held receive",
                                          ]
                                      );
    }

    // Whoever reads a topic generates its types from the document, so each needs a name: the events, and the types and cases inside them.
    [Test]
    public async Task Should_Name_Every_Type_In_The_Events_Of_A_Topic()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new() { EnvironmentName = "Production", ApplicationName = "Launch.Control" });
        AddSettings(builder.Services);
        using var host = await builder.ConfigureDovetail(Cancellation);

        var model = await host.Services.GetRequiredKeyedService<IAsyncApiDocumentProvider>("internal").GetAsyncApiDocumentAsync(Cancellation);
        var document = JsonNode.Parse(model.SerializeAsJson(AsyncApiVersion.AsyncApi3_0))!;

        var payloads = document["channels"]!.AsObject().SelectMany(static z => z.Value!["messages"]!.AsObject()).Select(static z => Reference(z.Value!["payload"]));
        await payloads.Should().BeEquivalentTo(["rocketLaunched", "countdownHeld", "rocketsRetired", "missionOutcome", "crewAssigned"]);
        var schemas = document["components"]!["schemas"]!.AsObject();
        await schemas.Select(static z => z.Key)
                     .Should().BeEquivalentTo(
                          ["rocketLaunched", "countdownHeld", "rocketsRetired", "missionOutcome", "crewAssigned", "astronaut", "landed", "launchWindow", "lost"]
                      );
        await schemas["missionOutcome"]!["anyOf"]!.AsArray().Select(Reference).Should().BeEquivalentTo(["landed", "lost"]);
        await Reference(schemas["rocketLaunched"]!["properties"]!["window"]).Should().BeEqualTo("launchWindow");
        var crew = schemas["crewAssigned"]!["properties"]!;
        await Reference(crew["commander"]).Should().BeEqualTo("astronaut");
        await Reference(crew["crew"]!["items"]).Should().BeEqualTo("astronaut");
        await crew["window"]!["anyOf"]!.ToJsonString().Should().BeEqualTo("""[{"type":"null"},{"$ref":"#/components/schemas/launchWindow"}]""");

        static string? Reference(JsonNode? node) => node?["$ref"]?.GetValue<string>().Split('/')[^1];
    }

    // The analyzer writes the headers and the package the message, so nothing else keeps them alike.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Describe_The_Properties_A_Message_Has(bool traced)
    {
        using var broker = new FakeServiceBus();
        var builder = Host.CreateEmptyApplicationBuilder(new() { ApplicationName = "Launch.Control" });
        builder.Services.AddLaunchEvents().Configure<AzureServiceBusOptions>(options => options.ConnectionString = broker.ConnectionString);
        await using var services = builder.Services.BuildServiceProvider();
        var listing = services.GetRequiredService<EventHostMetadata>().Events.Single(static z => z.EventType == typeof(CountdownHeld));
        var headers = JsonNode.Parse(listing.Headers!)!;
        var outgoing = new OutgoingEvent
        {
            Id = "1",
            Name = listing.Name,
            Content = "{}"u8.ToArray(),
            Time = DateTimeOffset.UnixEpoch,
            TraceParent = traced ? "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01" : null,
            TraceState = traced ? "vendor=value" : null,
        };

        await AzureServiceBusEventSender.Create(services, listing.Address!).SendAsync([outgoing], Cancellation);
        var message = broker.Messages.Single();

        var described = headers["properties"]!.AsObject().Select(static z => z.Key).ToArray();
        var required = headers["required"]!.AsArray().Select(static z => z!.GetValue<string>());
        // Azure's client puts a trace of its own on a message that has none, when something listens to it.
        if (traced) await message.Properties.Keys.Should().BeEquivalentTo(described);
        else await message.Properties.Keys.Except(described).Should().BeEmpty();
        await required.Except(message.Properties.Keys).Should().BeEmpty();
        await message.Topic.Should().BeEqualTo(listing.Address);
        await JsonNode.Parse(listing.MessageBindings!)!["x-servicebus"]!["subject"]!.GetValue<string>().Should().BeEqualTo(message.Subject);
        foreach (var name in new[] { "cloudEvents_specversion", "cloudEvents_type" })
        {
            await headers["properties"]![name]!["const"]!.GetValue<string>().Should().BeEqualTo((string)message.Properties[name]);
        }
    }

    private static void AddSettings(IServiceCollection services)
    {
        services.AddDbContext<LaunchContext>(static options => options.UseNpgsql("Host=nowhere.invalid"));
        services.Configure<AzureServiceBusOptions>(static options => options.ConnectionString = Nowhere);
    }
}
