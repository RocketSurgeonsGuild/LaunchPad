using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Events;

using ServerSentEvents.Tests.Contracts;

namespace AzureServiceBus.Tests;

/// <summary>The application's data. The outbox is not mentioned: the event host's registration adds it.</summary>
public sealed class LaunchContext(DbContextOptions<LaunchContext> options) : DbContext(options)
{
    public DbSet<Launch> Launches => Set<Launch>();
}

public sealed class Launch
{
    public Guid Id { get; init; }

    public required string Pad { get; init; }
}

/// <summary>What the application tells other services. LaunchContext is the only DbContext there is, so the host doesn't name it.</summary>
[EventHost(EventTransport.AzureServiceBus)]
[Sends<RocketLaunched>]
[Sends<CountdownHeld>]
[Sends<Rockets.Retired>]
[Sends<MissionOutcome>]
[Sends<CrewAssigned>]
public static partial class LaunchEvents;

/// <summary>What the application tells its own clients: one of the events other services get too.</summary>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
[Sends<RocketLaunched>]
public static partial class LaunchStream;

/// <summary>What it tells the same clients over SignalR.</summary>
[EventHost(EventTransport.SignalR, AllowAnonymous = true)]
[Sends<RocketLaunched>]
public static partial class LaunchUpdates;
