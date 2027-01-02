using HotChocolate;
using HotChocolate.Authorization;
using HotChocolate.Types;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using NodaTime;

using Rocket.Surgery.LaunchPad.Api;

using Showcase.ControlRoom.Domain;
using Showcase.ControlRoom.Operations;
using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom;

/// <summary>What an operator does. The mutations are generated from the operations listed here, with their inputs and answers.</summary>
[ExtendObjectType(OperationTypeNames.Mutation)]
[Operation<LaunchNow.Request>]
[Operation<HoldLaunch.Request>]
[Operation<AbortFlight.Request>]
public partial class FlightMutations;

/// <summary>What the control room shows. These fields read the database themselves, so a policy guards them and not a request's access rule.</summary>
[ExtendObjectType(OperationTypeNames.Query)]
public class FlightQueries
{
    /// <summary>The policy of the fields here: the scope a request that lists the same would ask for.</summary>
    internal const string ReadsFlights = nameof(ReadsFlights);

    /// <summary>The flights, the next to leave first and then the latest.</summary>
    /// <param name="status">Only the flights of this status.</param>
    [Authorize(ReadsFlights)]
    public async Task<IReadOnlyList<FlightModel>> Flights(FlightStatus? status, ControlRoomContext context, CancellationToken cancellationToken) =>
        await context.Flights
                     .Where(flight => status == null || flight.Status == status)
                     .OrderByDescending(flight => flight.PlannedFor)
                     .Take(100)
                     .Select(FlightModel.Projection)
                     .ToListAsync(cancellationToken);

    /// <summary>One flight, or null when the control room doesn't know the launch.</summary>
    [Authorize(ReadsFlights)]
    public async Task<FlightModel?> Flight(LaunchId id, ControlRoomContext context, CancellationToken cancellationToken) =>
        await context.Flights.Where(flight => flight.Id == id).Select(FlightModel.Projection).FirstOrDefaultAsync(cancellationToken);

    /// <summary>What the control room heard and did, the latest first.</summary>
    /// <param name="take">How many lines, 50 unless it says otherwise and never more than 200.</param>
    [Authorize(ReadsFlights)]
    public async Task<IReadOnlyList<LogEntryModel>> MissionLog(int? take, ControlRoomContext context, CancellationToken cancellationToken) =>
        await context.Log
                     .OrderByDescending(entry => entry.At)
                     .Take(Math.Clamp(take ?? 50, 1, 200))
                     .Select(entry => new LogEntryModel(entry.LaunchId, entry.Message, entry.At))
                     .ToListAsync(cancellationToken);

    /// <summary>The pads, each with its place as a GeoJSON point.</summary>
    [Authorize(ReadsFlights)]
    public IReadOnlyList<Pad> Pads() => Domain.Pads.All;

    /// <summary>How a flight goes here: how long it takes, and how high its payload is released.</summary>
    [Authorize(ReadsFlights)]
    public FlightPlan FlightPlan(IOptions<ControlRoomOptions> options) => new(
        Duration.FromTimeSpan(options.Value.FlightTime),
        Duration.FromTimeSpan(options.Value.FlightTime * Trajectory.Separation),
        Duration.FromTimeSpan(options.Value.FlightTime * Trajectory.Deployment),
        options.Value.OrbitKilometers
    );
}

/// <summary>The timeline of every flight.</summary>
/// <param name="FlightTime">From the pad to the booster's landing.</param>
/// <param name="SeparationAfter">When the booster lets go.</param>
/// <param name="DeploymentAfter">When the payload is released.</param>
/// <param name="OrbitKilometers">The height of the orbit.</param>
public sealed record FlightPlan(Duration FlightTime, Duration SeparationAfter, Duration DeploymentAfter, int OrbitKilometers);
