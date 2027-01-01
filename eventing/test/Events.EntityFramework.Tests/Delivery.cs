using Rocket.Surgery.LaunchPad.Events;

namespace Events.EntityFramework.Tests;

/// <summary>What a message says about its event, as the inbox reads it.</summary>
internal sealed record Delivery(string Id, string? Source) : IReceivedEvent
{
    public string? Subscription => null;
    public DateTimeOffset? Time => null;
    public int DeliveryCount => 1;
}
