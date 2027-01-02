using Keryx;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.ControlRoom.Domain;
using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom.Operations;

public static partial class HoldLaunch
{
    /// <summary>Hold a launch, or let it go again</summary>
    /// <remarks>A launch on hold doesn't leave at its planned time. Once the hold is lifted it leaves at once if that time has passed.</remarks>
    /// <param name="Id">The launch.</param>
    /// <param name="Hold">True to hold it, false to lift the hold.</param>
    [RequireScope(Scopes.Control)]
    public sealed record Request(LaunchId Id, bool Hold) : IRequest<Result>;

    public readonly union Result(FlightModel, NotFound, Conflict, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, ControlRoomContext context, TimeProvider time, CancellationToken cancellationToken)
    {
        if (await context.Flights.FindAsync([request.Id], cancellationToken) is not { } flight) return new NotFound($"Flight {request.Id} was not found");
        if (flight.Status is not (FlightStatus.Planned or FlightStatus.Ready)) return new Conflict($"Flight {request.Id} is {flight.Status} and can't be held any more");
        if (flight.OnHold == request.Hold) return FlightModel.From(flight);

        flight.OnHold = request.Hold;
        context.Log.Add(new() { LaunchId = flight.Id, Message = request.Hold ? $"{flight.Mission} is on hold." : $"The hold of {flight.Mission} is lifted.", At = time.GetUtcNow() });
        await context.SaveChangesAsync(cancellationToken);
        return FlightModel.From(flight);
    }
}
