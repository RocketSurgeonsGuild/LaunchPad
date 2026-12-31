using Events.AzureServiceBus.Tests.Broker;

using Events.Producers.ServerSentEvents.Tests.Contracts;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     An application that only declares an event host: what it publishes is saved in its database with its own changes, and reaches the broker.
///     <see cref="ServiceBusEmulatorTests" /> does the same with Floci's emulator in place of the listener.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
[NotInParallel]
public class EventHostTests(DatabaseServer server)
{
    [Test]
    public async Task Should_Send_What_Is_Committed_In_The_Trace_Of_Its_Request()
    {
        using var spans = new Spans();
        using var broker = new FakeServiceBus();
        using var received = new SemaphoreSlim(0);
        broker.Taken += _ => received.Release();
        using var host = await Application.Start(server, broker.ConnectionString, broker.AdministrationConnectionString);
        var rocket = Guid.NewGuid();

        var rolledBack = await host.Launch(new(Guid.NewGuid(), "rolled back", LaunchWindow.Primary), rollBack: true);
        // The application receives it too, and its handler publishes an event of its own for the backup window alone.
        var trace = await host.Launch(new(rocket, "39A", LaunchWindow.Primary));
        for (var i = 0; i < 2; i++) await ( await received.WaitAsync(TimeSpan.FromSeconds(30)) ).Should().BeTrue();
        await host.StopAsync();

        await broker.Created.Should().BeEquivalentTo(
            ["RocketLaunched", "countdown.held", "RocketsRetired", "MissionOutcome", "CrewAssigned", "RocketLaunched/Subscriptions/launch-control", "countdown.held/Subscriptions/launch-control"]
        );
        await broker.Messages.Count.Should().BeEqualTo(2);
        var launched = broker.Messages.Single(message => message.Topic == "RocketLaunched");
        await launched.Body.Should().BeEqualTo($$"""{"rocketId":"{{rocket}}","pad":"39A","window":"primary"}""");
        await launched.Properties["cloudEvents_source"].Should().BeEqualTo("/Launch.Control");
        await launched.Properties["tracestate"].Should().BeEqualTo("vendor=value");
        // A union is sent as the case it holds.
        await broker.Messages.Single(message => message.Topic == "MissionOutcome").Body.Should().BeEqualTo("""{"site":"39A"}""");

        // The request was over before its event was sent.
        var publish = spans.All.Single(span => span.OperationName == "publish RocketLaunched" && span.TraceId == trace);
        // LaunchStream and LaunchUpdates push it to the application's own clients too.
        var send = spans.All.Single(span => span.OperationName == "send RocketLaunched" && span.GetTagItem("messaging.system") is "servicebus");
        await send.TraceId.Should().BeEqualTo(trace);
        await send.ParentSpanId.Should().BeEqualTo(publish.SpanId);
        await launched.Properties["traceparent"].Should().BeEqualTo(publish.Id);
        await spans.All.Count(span => span.OperationName == "send RocketLaunched" && span.ParentSpanId == publish.SpanId).Should().BeEqualTo(3);
        await spans.All.Any(span => span.TraceId == rolledBack && span.OperationName.StartsWith("send", StringComparison.Ordinal)).Should().BeFalse();
    }
}
