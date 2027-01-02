using Rocket.Surgery.LaunchPad.Events;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Received;
using Showcase.LaunchSite.Domain;

namespace Showcase.LaunchSite.Receipts;

public static partial class OnBoosterCompleted
{
    public sealed record Message(BoosterCompleted Event) : Received<BoosterCompleted>(Event);

    // The inbox has begun a transaction when this runs, and commits it when the answer is Done.
    private static async ValueTask<Outcome> Handle(Message message, LaunchSiteContext context, PadCrew crew, TimeProvider time, CancellationToken cancellationToken)
    {
        var booster = message.Event;
        // The factory says it is finished when the transport leaves. It is in the inventory when the transport is here: until then the
        // event waits at Service Bus, and is delivered again.
        var wait = booster.ArrivesAt - time.GetUtcNow();
        if (wait > TimeSpan.Zero) return new Retry(wait) { Reason = $"Booster {booster.SerialNumber} is still on the road." };

        context.Boosters.Add(
            new() { Id = BoosterId.Create(booster.BoosterId), SerialNumber = booster.SerialNumber, Engines = booster.Engines, Status = StockStatus.Available, ArrivedAt = booster.ArrivesAt }
        );
        await context.SaveChangesAsync(cancellationToken);
        await crew.MountAsync(cancellationToken);
        return new Done();
    }
}

public static partial class OnPayloadCompleted
{
    public sealed record Message(PayloadCompleted Event) : Received<PayloadCompleted>(Event);

    private static async ValueTask<Outcome> Handle(Message message, LaunchSiteContext context, PadCrew crew, TimeProvider time, CancellationToken cancellationToken)
    {
        var payload = message.Event;
        var wait = payload.ArrivesAt - time.GetUtcNow();
        if (wait > TimeSpan.Zero) return new Retry(wait) { Reason = $"Payload {payload.Name} is still on the road." };

        context.Payloads.Add(
            new()
            {
                Id = PayloadId.Create(payload.PayloadId),
                Name = payload.Name,
                Kind = payload.Kind,
                MassKilograms = payload.MassKilograms,
                Status = StockStatus.Available,
                ArrivedAt = payload.ArrivesAt,
            }
        );
        await context.SaveChangesAsync(cancellationToken);
        await crew.MountAsync(cancellationToken);
        return new Done();
    }
}
