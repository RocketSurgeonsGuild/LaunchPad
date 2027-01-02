using Keryx;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.ControlRoom.Domain;
using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom.Operations;

/// <summary>
///     One look of the flight director at every flight: a rocket whose time has come leaves, and one in flight goes on to what comes next. No
///     API has it: <see cref="FlightDirector" /> sends it, as the control room itself.
/// </summary>
public static partial class AdvanceFlights
{
    [RequireScope(Scopes.Fly)]
    public sealed record Request : IRequest<Result>;

    /// <param name="Positions">Where each rocket in flight is now.</param>
    /// <param name="Changes">The flights that changed since the watchers were told last.</param>
    public sealed record Response(IReadOnlyList<RocketPosition> Positions, IReadOnlyList<FlightChanged> Changes);

    public readonly union Result(Response, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(
        Request request,
        ControlRoomContext context,
        IEventPublisher events,
        IOptions<ControlRoomOptions> options,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        var now = time.GetUtcNow();
        var settings = options.Value;
        var positions = new List<RocketPosition>();

        var due = await context.Flights
                               .Where(flight => flight.Status == FlightStatus.Ready && !flight.OnHold && flight.PlannedFor <= now)
                               .ToListAsync(cancellationToken);
        foreach (var flight in due)
        {
            await flight.Launch(context, events, now, "Its time had come", cancellationToken);
        }

        // Those that left just now are tracked by the context and not in the database yet.
        var flying = await context.Flights.Where(flight => flight.Status == FlightStatus.InFlight).ToListAsync(cancellationToken);
        foreach (var flight in flying.Concat(due).Distinct())
        {
            var progress = Math.Clamp(( now - flight.LaunchedAt.GetValueOrDefault(now) ) / settings.FlightTime, 0, 1);
            if (progress < Trajectory.Separation)
            {
                var lostAt = Trajectory.LostAt(flight.Id, settings.LossChance);
                if (flight.AbortReason is not null || progress >= lostAt)
                {
                    var phase = Trajectory.Positions(flight, progress, settings.OrbitKilometers, now).First().Phase;
                    flight.Status = FlightStatus.Lost;
                    flight.LostAt = now;
                    context.Log.Add(
                        new()
                        {
                            LaunchId = flight.Id,
                            Message = flight.AbortReason is { } reason ? $"{flight.Mission} was aborted: {reason}" : $"{flight.Mission} was lost during {phase}.",
                            At = now,
                        }
                    );
                    await events.PublishAsync(new RocketLost(flight.Id, phase, now), cancellationToken: cancellationToken);
                    continue;
                }
            }

            if (progress >= Trajectory.Deployment && flight.PayloadDeployedAt is null)
            {
                flight.PayloadDeployedAt = now;
                context.Log.Add(new() { LaunchId = flight.Id, Message = $"{flight.PayloadName} is in its orbit, {settings.OrbitKilometers} km up.", At = now });
                await events.PublishAsync(
                    new PayloadDeployed(flight.Id, flight.PayloadId.GetValueOrDefault(), settings.OrbitKilometers, now),
                    cancellationToken: cancellationToken
                );
            }

            positions.AddRange(Trajectory.Positions(flight, progress, settings.OrbitKilometers, now));

            if (progress < 1) continue;
            flight.Status = FlightStatus.Completed;
            if (Trajectory.Lands(flight.Id, settings.LandingFailureChance))
            {
                flight.BoosterLandedAt = now;
                context.Log.Add(new() { LaunchId = flight.Id, Message = $"Booster {flight.BoosterSerialNumber} has landed.", At = now });
                await events.PublishAsync(new BoosterReturned(flight.Id, flight.BoosterId.GetValueOrDefault(), now), cancellationToken: cancellationToken);
            }
            else
            {
                flight.BoosterLostAt = now;
                context.Log.Add(new() { LaunchId = flight.Id, Message = $"Booster {flight.BoosterSerialNumber} missed its landing.", At = now });
                await events.PublishAsync(new BoosterLost(flight.Id, flight.BoosterId.GetValueOrDefault(), now), cancellationToken: cancellationToken);
            }
        }

        // Whatever changed a flight, here or in a handler: the watchers are told once it is saved.
        var untold = await context.Flights.Where(flight => flight.ToldStatus == null || flight.ToldStatus != flight.Status).ToListAsync(cancellationToken);
        var changes = new List<FlightChanged>();
        foreach (var flight in untold.Concat(context.Flights.Local.Where(flight => flight.ToldStatus != flight.Status)).Distinct())
        {
            flight.ToldStatus = flight.Status;
            changes.Add(new(flight.Id, flight.Mission, flight.Status, now));
        }

        await context.SaveChangesAsync(cancellationToken);
        return new Response(positions, changes);
    }
}
