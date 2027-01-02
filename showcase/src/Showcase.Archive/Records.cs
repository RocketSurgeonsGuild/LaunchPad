using Rocket.Surgery.LaunchPad.Events;

using Showcase.Archive.Received;

namespace Showcase.Archive;

/// <summary>Writes a record down, and says so once when the mission is over.</summary>
public sealed class Archivist(ArchiveContext context, IEventPublisher events, TimeProvider time)
{
    /// <summary>
    ///     Saves the record. The event of a mission that is over is kept in the outbox by the same save, inside the inbox's transaction: a
    ///     delivery that fails leaves neither, and one that is repeated publishes nothing twice.
    /// </summary>
    public async ValueTask<Outcome> FileAsync(Mission mission, CancellationToken cancellationToken)
    {
        if (mission is { IsOver: true, ClosedAt: null })
        {
            mission.ClosedAt = time.GetUtcNow();
            await events.PublishAsync(new MissionClosed(mission.LaunchId, mission.Outcome, mission.Booster, mission.ClosedAt.Value), cancellationToken: cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}

public static partial class OnRocketLaunched
{
    public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ArchiveContext context, Archivist archivist, CancellationToken cancellationToken)
    {
        var mission = await context.MissionOf(message.Event.LaunchId, cancellationToken);
        mission.BoosterId = message.Event.BoosterId;
        mission.PayloadId = message.Event.PayloadId;
        mission.LaunchedAt = message.Event.LaunchedAt;
        return await archivist.FileAsync(mission, cancellationToken);
    }
}

public static partial class OnPayloadDeployed
{
    public sealed record Message(PayloadDeployed Event) : Received<PayloadDeployed>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ArchiveContext context, Archivist archivist, CancellationToken cancellationToken)
    {
        var mission = await context.MissionOf(message.Event.LaunchId, cancellationToken);
        mission.PayloadId = message.Event.PayloadId;
        mission.OrbitKilometers = message.Event.OrbitKilometers;
        mission.Outcome = MissionOutcome.Deployed;
        return await archivist.FileAsync(mission, cancellationToken);
    }
}

public static partial class OnRocketLost
{
    public sealed record Message(RocketLost Event) : Received<RocketLost>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ArchiveContext context, Archivist archivist, CancellationToken cancellationToken)
    {
        var mission = await context.MissionOf(message.Event.LaunchId, cancellationToken);
        mission.Outcome = MissionOutcome.Lost;
        return await archivist.FileAsync(mission, cancellationToken);
    }
}

public static partial class OnBoosterReturned
{
    public sealed record Message(BoosterReturned Event) : Received<BoosterReturned>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ArchiveContext context, Archivist archivist, CancellationToken cancellationToken)
    {
        var mission = await context.MissionOf(message.Event.LaunchId, cancellationToken);
        mission.BoosterId = message.Event.BoosterId;
        mission.Booster = BoosterOutcome.Returned;
        return await archivist.FileAsync(mission, cancellationToken);
    }
}

public static partial class OnBoosterLost
{
    public sealed record Message(BoosterLost Event) : Received<BoosterLost>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ArchiveContext context, Archivist archivist, CancellationToken cancellationToken)
    {
        var mission = await context.MissionOf(message.Event.LaunchId, cancellationToken);
        mission.BoosterId = message.Event.BoosterId;
        mission.Booster = BoosterOutcome.Lost;
        return await archivist.FileAsync(mission, cancellationToken);
    }
}
