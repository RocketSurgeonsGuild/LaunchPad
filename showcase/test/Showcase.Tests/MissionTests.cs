using System.Net;
using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Showcase.Tests;

/// <summary>
///     One mission through every service, as the mission tool's service account: what the showcase is for. Each step waits for what the
///     step before it sent over Service Bus, so the test passes only when the events arrive.
/// </summary>
[NeedsDocker]
[ClassDataSource<ShowcaseApplication>(Shared = SharedType.PerTestSession)]
public class MissionTests(ShowcaseApplication application)
{
    [Test]
    [Timeout(600_000)]
    public async Task Should_Fly_A_Mission_From_The_Order_To_Orbit(CancellationToken cancellationToken)
    {
        using var launchSite = application.CreateClient("launch-site");
        using var controlRoom = application.CreateClient("control-room");
        controlRoom.Timeout = Timeout.InfiniteTimeSpan;
        var factory = application.CreateFactoryClient();
        var mission = $"Test {Guid.NewGuid():N}";

        // The factory builds a booster and a payload, and each arrives at the launch site (factory.booster-completed, factory.payload-completed).
        var before = await Inventory();
        await factory.OrderBoosterAsync(new() { Engines = 9 }, cancellationToken: cancellationToken);
        await factory.OrderPayloadAsync(new() { Name = mission, Kind = Factory.PayloadKind.Satellite, MassKilograms = 500 }, cancellationToken: cancellationToken);
        await Until(async () => await Inventory() is var now && now.Boosters > before.Boosters && now.Payloads > before.Payloads, "the launch site has the booster and the payload");

        // Somebody watches: the control room's stream of positions, as the dashboard reads it.
        using var stream = await controlRoom.GetStreamAsync("/events/telemetry-stream", cancellationToken);

        // The launch site plans the launch, mounts the rocket (launch-site.launch-planned, launch-site.booster-ready) and the control room
        // launches it when its time has come.
        using var planned = await launchSite.SendAsync(
            new(HttpMethod.Post, "/api/v1/launches")
            {
                Content = JsonContent.Create(new JsonObject { ["mission"] = mission, ["pad"] = "39A", ["plannedFor"] = DateTimeOffset.UtcNow.AddSeconds(15) }),
                Headers = { { "Idempotency-Key", Guid.NewGuid().ToString() } },
            },
            cancellationToken
        );
        await Assert.That(planned.StatusCode).IsEqualTo(HttpStatusCode.Created).Because(await planned.Content.ReadAsStringAsync(cancellationToken));
        var id = ( await planned.Content.ReadFromJsonAsync<JsonObject>(cancellationToken) )!["id"]!.GetValue<string>();

        // It flies: a position of this mission comes over the stream (control-room.rocket-position).
        await foreach (var item in SseParser.Create(stream).EnumerateAsync(cancellationToken))
        {
            if (item.EventType == "control-room.rocket-position" && JsonNode.Parse(item.Data)!["mission"]!.GetValue<string>() == mission) break;
        }

        // The launch site heard of the launch (control-room.rocket-launched), and then of its end: the payload in its orbit
        // (control-room.payload-deployed) or the rocket lost (control-room.rocket-lost), as the flight went.
        await Until(async () => await Status() is "completed" or "lost", "the launch is over at the launch site");
        if (await Status() == "completed")
        {
            // The payload is gone for good, and the booster comes back unless it was lost on the way down.
            await Until(async () => ( await Inventory() ).Payloads == before.Payloads, "the payload has left the inventory");
        }

        async Task<string> Status() => ( await launchSite.GetFromJsonAsync<JsonObject>($"/api/v1/launches/{id}", cancellationToken) )!["status"]!.GetValue<string>();

        async Task<(int Boosters, int Payloads)> Inventory()
        {
            var inventory = ( await launchSite.GetFromJsonAsync<JsonObject>("/api/v1/inventory", cancellationToken) )!;
            return ( inventory["boosters"]!.GetValue<int>(), inventory["payloads"]!.GetValue<int>() );
        }

        async Task Until(Func<Task<bool>> reached, string what)
        {
            var waited = System.Diagnostics.Stopwatch.StartNew();
            while (!await reached())
            {
                if (waited.Elapsed > TimeSpan.FromMinutes(3))
                {
                    throw new TimeoutException(
                        $"Not after three minutes: {what}.{await application.Describe("factory")}{await application.Describe("launch-site")}{await application.Describe("control-room")}"
                    );
                }

                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }
    }

    [Test]
    [Timeout(120_000)]
    public async Task Should_Describe_The_Events_Of_Each_Service(CancellationToken cancellationToken)
    {
        // The documents the receivers' event types are generated from, as the running services serve them.
        foreach (var service in (string[])["launch-site", "control-room"])
        {
            using var client = application.CreateClient(service);
            using var document = JsonDocument.Parse(await client.GetStringAsync("/asyncapi/internal.json", cancellationToken));
            await Assert.That(document.RootElement.GetProperty("asyncapi").GetString()).StartsWith("3.");
            await Assert.That(document.RootElement.GetProperty("channels").EnumerateObject().Count()).IsGreaterThan(0);
        }
    }
}
