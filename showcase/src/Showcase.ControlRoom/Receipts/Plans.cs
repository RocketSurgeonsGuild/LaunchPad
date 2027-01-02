using Rocket.Surgery.LaunchPad.Events;

using Showcase.ControlRoom.Domain;
using Showcase.Events;

namespace Showcase.ControlRoom.Receipts;

public static partial class OnLaunchPlanned
{
    public sealed record Message(LaunchPlanned Event) : Received<LaunchPlanned>(Event);

    // The inbox has begun a transaction when this runs, and commits it when the answer is Done.
    private static async ValueTask<Outcome> Handle(Message message, ControlRoomContext context, TimeProvider time, CancellationToken cancellationToken)
    {
        var plan = message.Event;
        if (await context.Flights.FindAsync([plan.LaunchId], cancellationToken) is not { } flight)
        {
            context.Flights.Add(
                new() { Id = plan.LaunchId, Mission = plan.Mission, Pad = plan.Pad, PlannedFor = plan.PlannedFor, PlanRevision = plan.Revision, Status = FlightStatus.Planned }
            );
            context.Log.Add(new() { LaunchId = plan.LaunchId, Message = $"{plan.Mission} is planned for pad {plan.Pad}.", At = time.GetUtcNow() });
        }
        // The launch site sends the event again for each change of the plan. Service Bus keeps no order, so an older one can come last.
        else if (plan.Revision > flight.PlanRevision && flight.Status is FlightStatus.Planned or FlightStatus.Ready)
        {
            flight.Mission = plan.Mission;
            flight.Pad = plan.Pad;
            flight.PlannedFor = plan.PlannedFor;
            flight.PlanRevision = plan.Revision;
            context.Log.Add(new() { LaunchId = plan.LaunchId, Message = $"The plan of {plan.Mission} has changed.", At = time.GetUtcNow() });
        }

        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}

public static partial class OnLaunchCancelled
{
    public sealed record Message(LaunchCancelled Event) : Received<LaunchCancelled>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ControlRoomContext context, CancellationToken cancellationToken)
    {
        // The plan may still be on its way: it is another topic, and nothing says which event comes first.
        if (await context.Flights.FindAsync([message.Event.LaunchId], cancellationToken) is not { } flight) return new Retry(TimeSpan.FromSeconds(2)) { Reason = "The control room hasn't heard of this launch yet." };
        if (flight.Status is not (FlightStatus.Planned or FlightStatus.Ready)) return new Reject("AlreadyLaunched") { Description = $"Flight {flight.Id} is {flight.Status} and can't be cancelled." };

        flight.Status = FlightStatus.Cancelled;
        context.Log.Add(new() { LaunchId = flight.Id, Message = $"{flight.Mission} is cancelled: {message.Event.Reason}", At = message.Event.CancelledAt });
        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}

public static partial class OnBoosterReady
{
    public sealed record Message(BoosterReady Event) : Received<BoosterReady>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ControlRoomContext context, CancellationToken cancellationToken)
    {
        var ready = message.Event;
        if (await context.Flights.FindAsync([ready.LaunchId], cancellationToken) is not { } flight) return new Retry(TimeSpan.FromSeconds(2)) { Reason = "The control room hasn't heard of this launch yet." };
        if (flight.Status != FlightStatus.Planned) return new Done();

        flight.Status = FlightStatus.Ready;
        flight.BoosterId = ready.BoosterId;
        flight.BoosterSerialNumber = ready.BoosterSerialNumber;
        flight.PayloadId = ready.PayloadId;
        flight.PayloadName = ready.PayloadName;
        context.Log.Add(
            new() { LaunchId = flight.Id, Message = $"Booster {ready.BoosterSerialNumber} stands on pad {flight.Pad} with {ready.PayloadName}.", At = ready.ReadyAt }
        );
        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}
