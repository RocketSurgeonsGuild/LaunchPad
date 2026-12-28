using System.Diagnostics;

using AzureServiceBus.Tests.Broker;

using Rocket.Surgery.LaunchPad.Events;

using ServerSentEvents.Tests.Contracts;

namespace AzureServiceBus.Tests;

/// <summary>
///     An application that only declares an event host: what it publishes is saved in PostgreSQL with its own changes, and reaches the broker.
///     <see cref="ServiceBusEmulatorTests" /> does the same with Floci's emulator in place of the listener.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[NotInParallel]
public class EventHostTests(PostgreSql postgreSql)
{
    [Test]
    public async Task Should_Send_What_Is_Committed_In_The_Trace_Of_Its_Request()
    {
        var spans = new System.Collections.Concurrent.ConcurrentQueue<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == EventsInstrumentation.Name,
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Enqueue,
        };
        ActivitySource.AddActivityListener(listener);
        using var broker = new FakeServiceBus();
        using var received = new SemaphoreSlim(0);
        broker.Taken += _ => received.Release();
        using var host = await Application.Start(postgreSql, broker.ConnectionString, broker.AdministrationConnectionString);
        var rocket = Guid.NewGuid();

        var rolledBack = await host.Launch(new(Guid.NewGuid(), "rolled back", LaunchWindow.Primary), rollBack: true);
        var trace = await host.Launch(new(rocket, "39A", LaunchWindow.Backup));
        for (var i = 0; i < 2; i++) await ( await received.WaitAsync(TimeSpan.FromSeconds(30)) ).Should().BeTrue();
        await host.StopAsync();

        await broker.Created.Should().BeEquivalentTo(["RocketLaunched", "countdown.held", "RocketsRetired", "MissionOutcome", "CrewAssigned"]);
        await broker.Messages.Count.Should().BeEqualTo(2);
        var launched = broker.Messages.Single(message => message.Topic == "RocketLaunched");
        await launched.Body.Should().BeEqualTo($$"""{"rocketId":"{{rocket}}","pad":"39A","window":"backup"}""");
        await launched.Properties["cloudEvents_source"].Should().BeEqualTo("/Launch.Control");
        await launched.Properties["tracestate"].Should().BeEqualTo("vendor=value");
        // A union is sent as the case it holds.
        await broker.Messages.Single(message => message.Topic == "MissionOutcome").Body.Should().BeEqualTo("""{"site":"39A"}""");

        // The request was over before its event was sent.
        var publish = spans.Single(span => span.OperationName == "publish RocketLaunched" && span.TraceId == trace);
        // LaunchStream and LaunchUpdates push it to the application's own clients too.
        var send = spans.Single(span => span.OperationName == "send RocketLaunched" && span.GetTagItem("messaging.system") is "servicebus");
        await send.TraceId.Should().BeEqualTo(trace);
        await send.ParentSpanId.Should().BeEqualTo(publish.SpanId);
        await launched.Properties["traceparent"].Should().BeEqualTo(publish.Id);
        await spans.Count(span => span.OperationName == "send RocketLaunched" && span.ParentSpanId == publish.SpanId).Should().BeEqualTo(3);
        await spans.Any(span => span.TraceId == rolledBack && span.OperationName.StartsWith("send", StringComparison.Ordinal)).Should().BeFalse();
    }
}
