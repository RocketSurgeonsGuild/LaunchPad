using Rocket.Surgery.LaunchPad.Events;

using Showcase.ControlRoom.Domain;
using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom.Receipts;

// The control room only notes what the factory finishes: the same events are the launch site's inventory. Each subscription gets its own copy.

public static partial class OnBoosterCompleted
{
    public sealed record Message(BoosterCompleted Event) : Received<BoosterCompleted>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ControlRoomContext context, CancellationToken cancellationToken)
    {
        context.Log.Add(new() { Message = $"The factory finished booster {message.Event.SerialNumber}, with {message.Event.Engines} engines.", At = message.Event.CompletedAt });
        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}

public static partial class OnPayloadCompleted
{
    public sealed record Message(PayloadCompleted Event) : Received<PayloadCompleted>(Event);

    private static async ValueTask<Outcome> Handle(Message message, ControlRoomContext context, CancellationToken cancellationToken)
    {
        context.Log.Add(new() { Message = $"The factory finished {message.Event.Name}, a {message.Event.Kind} of {message.Event.MassKilograms} kg.", At = message.Event.CompletedAt });
        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}
