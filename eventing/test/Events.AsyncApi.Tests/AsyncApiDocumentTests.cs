using System.Net;
using System.Text.Json.Nodes;
using Bielu.AspNetCore.AsyncApi.Extensions;
using Bielu.AspNetCore.AsyncApi.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AsyncApi;

namespace Events.AsyncApi.Tests;

/// <summary>
///     An application that references Rocket.Surgery.LaunchPad.Events.AsyncApi serves an AsyncAPI document for each audience and version its event hosts
///     list events for, with no code of its own.
/// </summary>
public class AsyncApiDocumentTests
{
    [Test]
    [Arguments("internal")]
    [Arguments("internal-v4")]
    [Arguments("internal-v5")]
    [Arguments("private")]
    [Arguments("public-v2")]
    public async Task Should_Describe_The_Events_Of_Each_Audience_And_Version(string name)
    {
        await using var app = await Application.Start();

        var document = await app.Document(name);

        await AsyncApiSchema.Errors(document).Should().BeEmpty();
        await VerifyJson(document).UseParameters(name);
    }

    // Guards the tests that find no errors. The schema takes an object or a reference to one, so the errors name the object, not its member.
    [Test]
    [Arguments("operations/LaunchEvents.send.Liftoff/action", "shout", "/operations/LaunchEvents.send.Liftoff")]
    [Arguments("servers/sse/protocol", null, "/servers/sse")]
    [Arguments("channels/LaunchEvents/bindings", "none", "/channels/LaunchEvents")]
    [Arguments("id", "not a uri", "/id")]
    public async Task Should_Find_What_Is_Wrong_With_A_Document(string path, string? value, string location)
    {
        await using var app = await Application.Start();
        var document = await app.Read("public-v2");
        var names = path.Split('/');
        var parent = names[..^1].Aggregate(document, static (node, name) => node[name]!).AsObject();
        await parent.ContainsKey(names[^1]).Should().BeTrue();
        if (value is null) parent.Remove(names[^1]);
        else parent[names[^1]] = value;

        await AsyncApiSchema.Errors(document.ToJsonString()).Any(z => z.StartsWith($"{location}: ", StringComparison.Ordinal)).Should().BeTrue();
    }

    [Test]
    public async Task Should_Describe_A_Union_As_One_Message()
    {
        await using var app = await Application.Start();
        var document = await app.Read("internal");

        var payload = document["channels"]!["LaunchEvents"]!["messages"]!["MissionOutcome"]!["payload"]!["$ref"]!.GetValue<string>();
        var schema = document["components"]!["schemas"]![payload.Split('/')[^1]]!;

        await schema["anyOf"]!.AsArray().Select(static z => z!["$ref"]!.GetValue<string>())
                              .Should().BeEquivalentTo(["#/components/schemas/landed", "#/components/schemas/lost"]);
    }

    // The object model reads a date-like text as a date and writes it in the time zone of the machine, which would move it by a day.
    // It runs alone, as the time zone is that of the whole process.
    [Test]
    [NotInParallel]
    [Arguments("Pacific/Kiritimati", 14)]
    [Arguments("Pacific/Pago_Pago", -11)]
    public async Task Should_Write_Dates_As_They_Are_Whatever_The_Time_Zone(string zone, int offset)
    {
        var before = Environment.GetEnvironmentVariable("TZ");
        try
        {
            Environment.SetEnvironmentVariable("TZ", zone);
            TimeZoneInfo.ClearCachedData();
            if (!OperatingSystem.IsWindows()) await TimeZoneInfo.Local.BaseUtcOffset.Should().BeEqualTo(TimeSpan.FromHours(offset));
            await using var app = await Application.Start();

            var operation = ( await app.Read("public-v2") )["operations"]!["LaunchEvents.send.Liftoff"]!;

            await operation["x-deprecation-date"]!.GetValue<string>().Should().BeEqualTo("2026-01-31");
            await operation["x-sunset-date"]!.GetValue<string>().Should().BeEqualTo("2026-12-31");
        }
        finally
        {
            Environment.SetEnvironmentVariable("TZ", before);
            TimeZoneInfo.ClearCachedData();
        }
    }

    // Two generations at once, and a second one, name the types that share a name alike.
    [Test]
    public async Task Should_Write_The_Same_Document_Every_Time()
    {
        await using var app = await Application.Start();

        var documents = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => app.Document("internal")));

        await documents.Append(await app.Document("internal")).Distinct().Should().HaveCount(1);
    }

    [Test]
    public async Task Should_Use_The_Route_The_Endpoint_Is_Mapped_To()
    {
        await using var app = await Application.Start(map: static app =>
            {
                app.MapGroup("/tenants/{tenant:alpha}").MapLaunchEvents();
                app.MapLaunchEvents();
            }
        );

        var document = await app.Read("public-v2");
        var channels = document["channels"]!.AsObject();

        await AsyncApiSchema.Errors(document.ToJsonString()).Should().BeEmpty();
        await channels.Select(static z => $"{z.Key} {z.Value!["address"]}").Should().BeEquivalentTo(["LaunchEvents /events/launch", "LaunchEvents2 /tenants/{tenant}/events/launch"]);
        await channels["LaunchEvents2"]!["parameters"]!.AsObject().Select(static z => z.Key).Should().BeEquivalentTo(["tenant"]);
        await document["operations"]!.AsObject().Should().HaveCount(4);
    }

    [Test]
    public async Task Should_Leave_Out_A_Host_The_Application_Does_Not_Map()
    {
        await using var app = await Application.Start();

        var document = await app.Document("private");

        await document.Should().NotContain("ForgottenEvents");
        await document.Should().NotContain("padCleaned");
    }

    [Test]
    public async Task Should_Name_The_Server_The_Document_Is_Asked_From()
    {
        await using var app = await Application.Start(map: static app =>
            {
                app.UsePathBase("/launchpad");
                app.UseRouting();
                Application.MapHosts(app);
            }
        );
        using var client = app.GetTestClient();
        client.BaseAddress = new("https://events.example.com:8443/launchpad/");

        var document = await client.GetStringAsync(new Uri("asyncapi/internal.json", UriKind.Relative));
        var server = JsonNode.Parse(document)!["servers"]!["sse"]!;

        await AsyncApiSchema.Errors(document).Should().BeEmpty();
        await server["host"]!.GetValue<string>().Should().BeEqualTo("events.example.com:8443");
        await server["pathname"]!.GetValue<string>().Should().BeEqualTo("/launchpad");
        await server["protocol"]!.GetValue<string>().Should().BeEqualTo("sse");
    }

    [Test]
    public async Task Should_Keep_What_The_Application_Says_Of_A_Document()
    {
        await using var app = await Application.Start(static builder => builder.Services.Configure<AsyncApiOptions>(
                                                          "internal",
                                                          static options => options.WithInfo("Launches", "4.2.0").AddServer("production", "events.example.com", "sse")
                                                      )
        );

        var document = await app.Read("internal");

        await AsyncApiSchema.Errors(document.ToJsonString()).Should().BeEmpty();
        await document["info"]!["title"]!.GetValue<string>().Should().BeEqualTo("Launches");
        await document["servers"]!.AsObject().Select(static z => $"{z.Key} {z.Value!["host"]}").Should().BeEquivalentTo(["production events.example.com"]);
        await document["channels"]!["CrewEvents"]!["servers"]![0]!["$ref"]!.GetValue<string>().Should().BeEqualTo("#/servers/production");
    }

    [Test]
    public async Task Should_Add_The_Events_To_A_Document_The_Application_Added()
    {
        await using var app = await Application.Start(static builder => builder.Services.AddAsyncApi("internal", static options => options.WithInfo("Launches", "4.2.0")));

        var document = await app.Read("internal");

        await document["info"]!["title"]!.GetValue<string>().Should().BeEqualTo("Launches");
        await document["channels"]!.AsObject().Should().HaveCount(2);
    }

    [Test]
    public async Task Should_Leave_The_Endpoint_To_An_Application_That_Maps_It()
    {
        await using var app = await Application.Start(map: static app =>
            {
                Application.MapHosts(app);
                app.MapGet("/asyncapi/{documentName}.json", static () => Results.Text("mine"));
            }
        );

        await ( await app.Document("internal") ).Should().BeEqualTo("mine");
    }

    [Test]
    public async Task Should_Not_Find_A_Document_Nobody_Lists_An_Event_For()
    {
        await using var app = await Application.Start();

        using var response = await app.GetTestClient().GetAsync(new Uri("/asyncapi/public-v1.json", UriKind.Relative));

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
    }

    // What a transport on a broker says of itself, by hand: this package knows none of it.
    [Test]
    public async Task Should_Describe_A_Transport_It_Does_Not_Know()
    {
        await using var app = await Application.Start(static builder => builder.Services.AddEventHost(Broker("Billing", EventDirection.Receive)).AddEventHost(Broker("Launches", EventDirection.Send)));

        var document = await app.Document("internal-broker");

        await AsyncApiSchema.Errors(document).Should().BeEmpty();
        // Verify leaves out an empty object.
        await JsonNode.Parse(document)!["servers"]!["amqp"]!["variables"]!.AsObject().Select(static z => z.Key).Should().BeEquivalentTo(["namespace"]);
        await VerifyJson(document);
    }

    // A worker service has no endpoints and no request.
    [Test]
    public async Task Should_Describe_The_Events_Of_An_Application_Without_Endpoints()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new() { EnvironmentName = "Production", ApplicationName = "Worker" });
        builder.Services.ConfigureHttpJsonOptions(static options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver()));
        builder.Services.AddEventHost(Broker("Billing", EventDirection.Receive)).AddLaunchPadAsyncApi();
        using var host = builder.Build();

        var document = await host.Services.GetRequiredKeyedService<IAsyncApiDocumentProvider>("internal-broker").GetAsyncApiDocumentAsync();

        await document.Channels.Select(static z => z.Value.Address).Should().BeEquivalentTo(["rocket-launched"]);
        await document.Servers["amqp"].Host.Should().BeEqualTo("{namespace}.servicebus.windows.net");
    }

    private static EventHostMetadata Broker(string name, EventDirection direction) =>
        new(
            name,
            [
                new()
                {
                    EventType = typeof(Contracts.RocketLaunched),
                    Name = "RocketLaunched",
                    DocumentName = "internal-broker",
                    Direction = direction,
                    Description = "A rocket left its pad.",
                    Address = "rocket-launched",
                    AddressBindings = """{"x-servicebus":{"partitions":4,"ordered":false}}""",
                    Bindings = direction == EventDirection.Receive ? """{"x-servicebus":{"subscription":"billing","since":"2026-01-31"}}""" : null,
                    Headers = """{"type":"object","properties":{"cloudEvents_id":{"type":"string"},"cloudEvents_time":{"type":"string","examples":["2026-01-31"]}},"required":["cloudEvents_id"]}""",
                },
            ]
        )
        {
            Protocol = "amqp",
            Server = "{namespace}.servicebus.windows.net",
        };
}
