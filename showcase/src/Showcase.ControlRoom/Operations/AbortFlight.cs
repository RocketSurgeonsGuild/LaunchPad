using Keryx;

using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Showcase.ControlRoom.Domain;
using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom.Operations;

public static partial class AbortFlight
{
    /// <summary>End a flight on its way up</summary>
    /// <remarks>The rocket is destroyed, with its booster and its payload. After the separation there is nothing to abort any more.</remarks>
    /// <param name="Id">The launch.</param>
    /// <param name="Reason">Why the flight is ended.</param>
    [Validate]
    [RequireScope(Scopes.Control)]
    public sealed record Request(LaunchId Id, [property: NotEmpty, MaxLength(200)] string Reason) : IRequest<Result>;

    public readonly union Result(FlightModel, NotFound, Conflict, UnprocessableEntity, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(
        Request request,
        ControlRoomContext context,
        IOptions<ControlRoomOptions> options,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        if (await context.Flights.FindAsync([request.Id], cancellationToken) is not { } flight) return new NotFound($"Flight {request.Id} was not found");
        if (flight is not { Status: FlightStatus.InFlight, LaunchedAt: { } launchedAt }) return new Conflict($"Flight {request.Id} is {flight.Status}: only a rocket in flight can be aborted");
        if (( time.GetUtcNow() - launchedAt ) / options.Value.FlightTime >= Trajectory.Separation) return new Conflict($"Flight {request.Id} is past its separation");

        // The flight director ends it on its next look, which is where every flight ends.
        flight.AbortReason = request.Reason;
        await context.SaveChangesAsync(cancellationToken);
        return FlightModel.From(flight);
    }
}
