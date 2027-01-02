using Keryx;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.ControlRoom.Domain;
using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom.Operations;

public static partial class LaunchNow
{
    /// <summary>Launch a rocket that stands ready, before its planned time</summary>
    /// <param name="Id">The launch.</param>
    [RequireScope(Scopes.Control)]
    public sealed record Request(LaunchId Id) : IRequest<Result>;

    public readonly union Result(FlightModel, NotFound, Conflict, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, ControlRoomContext context, IEventPublisher events, TimeProvider time, CancellationToken cancellationToken)
    {
        if (await context.Flights.FindAsync([request.Id], cancellationToken) is not { } flight) return new NotFound($"Flight {request.Id} was not found");
        if (flight.Status != FlightStatus.Ready) return new Conflict($"Flight {request.Id} is {flight.Status}: only a rocket that stands ready can be launched");

        await flight.Launch(context, events, time.GetUtcNow(), "An operator launched it early", cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return FlightModel.From(flight);
    }

    /// <summary>The rocket leaves: the launch site hears of it through the outbox, with the same save.</summary>
    internal static async ValueTask Launch(this Flight flight, ControlRoomContext context, IEventPublisher events, DateTimeOffset now, string why, CancellationToken cancellationToken)
    {
        flight.Status = FlightStatus.InFlight;
        flight.OnHold = false;
        flight.LaunchedAt = now;
        context.Log.Add(new() { LaunchId = flight.Id, Message = $"{flight.Mission} lifted off from pad {flight.Pad}. {why}.", At = now });
        await events.PublishAsync(
            new RocketLaunched(flight.Id, flight.BoosterId.GetValueOrDefault(), flight.PayloadId.GetValueOrDefault(), now),
            cancellationToken: cancellationToken
        );
    }
}
