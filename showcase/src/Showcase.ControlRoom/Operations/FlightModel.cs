using System.Linq.Expressions;

using Showcase.ControlRoom.Domain;
using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom.Operations;

/// <summary>A flight, as the control room shows it.</summary>
/// <param name="Id">The launch.</param>
/// <param name="Mission">The name of the mission.</param>
/// <param name="Pad">The pad it leaves from.</param>
/// <param name="PlannedFor">When it is to leave.</param>
/// <param name="Status">Where it stands.</param>
/// <param name="OnHold">An operator holds it: it doesn't leave at its planned time.</param>
/// <param name="BoosterSerialNumber">The booster on the pad, once there is one.</param>
/// <param name="PayloadName">The payload on top, once there is one.</param>
/// <param name="LaunchedAt">When it left.</param>
/// <param name="PayloadDeployedAt">When its payload was released.</param>
/// <param name="BoosterLandedAt">When its booster touched down.</param>
/// <param name="BoosterLostAt">When its booster missed the landing.</param>
/// <param name="LostAt">When the rocket was lost.</param>
public sealed record FlightModel(
    LaunchId Id,
    string Mission,
    string Pad,
    DateTimeOffset PlannedFor,
    FlightStatus Status,
    bool OnHold,
    string? BoosterSerialNumber,
    string? PayloadName,
    DateTimeOffset? LaunchedAt,
    DateTimeOffset? PayloadDeployedAt,
    DateTimeOffset? BoosterLandedAt,
    DateTimeOffset? BoosterLostAt,
    DateTimeOffset? LostAt
)
{
    internal static Expression<Func<Flight, FlightModel>> Projection { get; } = flight => new(
        flight.Id,
        flight.Mission,
        flight.Pad,
        flight.PlannedFor,
        flight.Status,
        flight.OnHold,
        flight.BoosterSerialNumber,
        flight.PayloadName,
        flight.LaunchedAt,
        flight.PayloadDeployedAt,
        flight.BoosterLandedAt,
        flight.BoosterLostAt,
        flight.LostAt
    );

    private static readonly Func<Flight, FlightModel> Map = Projection.Compile();

    internal static FlightModel From(Flight flight) => Map(flight);
}

/// <summary>A line of the mission log.</summary>
/// <param name="LaunchId">The launch it is about, if it is about one.</param>
/// <param name="Message">What happened.</param>
/// <param name="At">When.</param>
public sealed record LogEntryModel(LaunchId? LaunchId, string Message, DateTimeOffset At);
