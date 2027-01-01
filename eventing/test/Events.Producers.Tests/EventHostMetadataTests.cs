using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>Which events an event host sends, as its outbox and what pushes to its clients ask it.</summary>
public partial class EventHostMetadataTests
{
    [Test]
    public async Task Should_Send_What_It_Lists_And_Nothing_Else()
    {
        var host = new EventHostMetadata("LaunchEvents", [Listing<Launched>(), Listing<Held>() with { Direction = EventDirection.Receive }]);

        await host.Sends<Launched>().Should().BeTrue();
        await host.Sends<Held>().Should().BeFalse();
        await host.Sends<Scrubbed>().Should().BeFalse();
        await host.FullName.Should().BeEqualTo("LaunchEvents");
    }

    // An application can receive what it sends.
    [Test]
    public async Task Should_Send_An_Event_It_Receives_Too()
    {
        var host = new EventHostMetadata("LaunchEvents", [Listing<Launched>() with { Direction = EventDirection.Receive }, Listing<Launched>()]);

        await host.Sends<Launched>().Should().BeTrue();
    }

    // Nobody would get it: its route, its topic and the clients know the other name.
    [Test]
    public async Task Should_Refuse_An_Event_That_Says_Another_Name()
    {
        var host = new EventHostMetadata("LaunchEvents", [Listing<Launched>() with { Name = "rocket.launched" }]) { FullName = "Sample.LaunchEvents" };

        await Assert.That(host.Sends<Launched>).Throws<InvalidOperationException>().WithMessageContaining($"Sample.LaunchEvents sends {typeof(Launched)} as 'rocket.launched', but its EventName is '{Name<Launched>()}'");
    }

    private static EventListing Listing<TEvent>()
        where TEvent : IEvent => new() { EventType = typeof(TEvent), Name = TEvent.EventName, DocumentName = "internal" };

    private static string Name<TEvent>()
        where TEvent : IEvent => TEvent.EventName;

    [Event]
    private sealed partial record Launched;

    [Event]
    private sealed partial record Held;

    [Event]
    private sealed partial record Scrubbed;
}
