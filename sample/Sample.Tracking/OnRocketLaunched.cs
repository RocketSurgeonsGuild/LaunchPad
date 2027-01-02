using Rocket.Surgery.LaunchPad.Events;

using Sample.Events;

namespace Sample.Tracking;

public static partial class OnRocketLaunched
{
    public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);

    // The inbox has begun a transaction when this runs, and commits it when the answer is Done.
    private static async ValueTask<Outcome> Handle(
        Message message,
        TrackingContext context,
        IEventPusher clients,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        var launch = message.Event;
        // The event is its producer's, so nothing validates it on the way in: the handler says what it can't use. No later delivery would change
        // either of these, so the event goes to the dead-letter queue at once.
        if (launch.Rocket is "") return new Reject("NoRocket") { Description = "The launch names no rocket." };
        if (GroundStation.ForPad(launch.Pad) is not { } station) return new Reject("UnknownPad") { Description = $"No ground station tracks pad {launch.Pad}." };

        var now = time.GetUtcNow();
        var wait = launch.LaunchedAt + station.Horizon - now;
        if (wait > TimeSpan.Zero) return new Retry(wait) { Reason = $"{launch.Rocket} is still below the horizon of {station.Name}." };

        context.Tracks.Add(new() { Id = Guid.CreateVersion7(), LaunchId = launch.LaunchId, Rocket = launch.Rocket, Station = station.Name, TrackedAt = now });
        await context.SaveChangesAsync(cancellationToken);
        // Browsers get it now, just before the inbox commits. Should that fail, the launch is delivered again and they hear of it twice.
        await clients.PushAsync(new RocketTracked(launch.LaunchId, launch.Rocket, station.Name, now), cancellationToken);
        return new Done();
    }
}
