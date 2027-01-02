using Rocket.Surgery.LaunchPad.Events;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Received;
using Showcase.LaunchSite.Domain;

namespace Showcase.LaunchSite.Receipts;

public static partial class OnRocketLaunched
{
    public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);

    private static async ValueTask<Outcome> Handle(Message message, LaunchSiteContext context, CancellationToken cancellationToken)
    {
        var flight = message.Event;
        // No later delivery would find it, so the event goes to the dead-letter queue at once.
        if (await context.Launches.FindAsync([LaunchId.Create(flight.LaunchId)], cancellationToken) is not { } launch) return new Reject("UnknownLaunch") { Description = $"The launch site has no launch {LaunchId.Create(flight.LaunchId)}." };

        launch.Status = LaunchStatus.Launched;
        launch.Revision++;
        // Both have left the launch site: the payload for good, the booster until it lands.
        if (await context.Boosters.FindAsync([BoosterId.Create(flight.BoosterId)], cancellationToken) is { } booster) booster.Status = StockStatus.Flying;
        if (await context.Payloads.FindAsync([PayloadId.Create(flight.PayloadId)], cancellationToken) is { } payload) payload.Status = StockStatus.Flying;
        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}

public static partial class OnBoosterReturned
{
    public sealed record Message(BoosterReturned Event) : Received<BoosterReturned>(Event);

    private static async ValueTask<Outcome> Handle(Message message, LaunchSiteContext context, PadCrew crew, CancellationToken cancellationToken)
    {
        if (await context.Boosters.FindAsync([BoosterId.Create(message.Event.BoosterId)], cancellationToken) is not { } booster) return new Reject("UnknownBooster") { Description = $"The launch site has no booster {BoosterId.Create(message.Event.BoosterId)}." };

        // Back in the hangar, and in the inventory again. The next planned launch gets it.
        booster.Status = StockStatus.Available;
        booster.Flights++;
        await context.SaveChangesAsync(cancellationToken);
        await crew.MountAsync(cancellationToken);
        return new Done();
    }
}

public static partial class OnPayloadDeployed
{
    public sealed record Message(PayloadDeployed Event) : Received<PayloadDeployed>(Event);

    private static async ValueTask<Outcome> Handle(Message message, LaunchSiteContext context, CancellationToken cancellationToken)
    {
        if (await context.Launches.FindAsync([LaunchId.Create(message.Event.LaunchId)], cancellationToken) is { } launch)
        {
            launch.Status = LaunchStatus.Completed;
            launch.Revision++;
        }

        if (await context.Payloads.FindAsync([PayloadId.Create(message.Event.PayloadId)], cancellationToken) is { } payload) payload.Status = StockStatus.Deployed;
        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}

public static partial class OnRocketLost
{
    public sealed record Message(RocketLost Event) : Received<RocketLost>(Event);

    private static async ValueTask<Outcome> Handle(Message message, LaunchSiteContext context, CancellationToken cancellationToken)
    {
        if (await context.Launches.FindAsync([LaunchId.Create(message.Event.LaunchId)], cancellationToken) is not { } launch) return new Reject("UnknownLaunch") { Description = $"The launch site has no launch {LaunchId.Create(message.Event.LaunchId)}." };

        launch.Status = LaunchStatus.Lost;
        launch.Revision++;
        // Neither comes back.
        if (launch.BoosterId is { } boosterId && await context.Boosters.FindAsync([boosterId], cancellationToken) is { } booster) booster.Status = StockStatus.Lost;
        if (launch.PayloadId is { } payloadId && await context.Payloads.FindAsync([payloadId], cancellationToken) is { } payload) payload.Status = StockStatus.Lost;
        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}

public static partial class OnBoosterLost
{
    public sealed record Message(BoosterLost Event) : Received<BoosterLost>(Event);

    private static async ValueTask<Outcome> Handle(Message message, LaunchSiteContext context, CancellationToken cancellationToken)
    {
        if (await context.Boosters.FindAsync([BoosterId.Create(message.Event.BoosterId)], cancellationToken) is not { } booster) return new Reject("UnknownBooster") { Description = $"The launch site has no booster {BoosterId.Create(message.Event.BoosterId)}." };

        // The payload made it, so the launch stays what it is. Only the booster is gone.
        booster.Status = StockStatus.Lost;
        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}
