using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom.Domain;

/// <summary>
///     The flight, made up: where a rocket is at each moment, and how it ends. Everything follows from the launch's ID and the time since it
///     left, so a control room that restarts flies on where it was.
/// </summary>
public static class Trajectory
{
    /// <summary>The booster lets go at the half of the flight.</summary>
    public const double Separation = 0.5;

    /// <summary>The payload is released at three quarters.</summary>
    public const double Deployment = 0.75;

    private const double LiftoffEnds = 0.08;
    private const double KilometersPerDegree = 111.32;

    /// <summary>The moment a rocket is lost, as a part of its flight, or null for one that makes it. Always before the separation.</summary>
    public static double? LostAt(LaunchId launch, double chance) => Roll(launch, 0) < chance ? 0.1 + ( Roll(launch, 8) * 0.35 ) : null;

    /// <summary>Whether the booster makes its landing.</summary>
    public static bool Lands(LaunchId launch, double failureChance) => Roll(launch, 4) >= failureChance;

    /// <summary>Where the rocket is, or its two parts after the separation.</summary>
    /// <param name="flight">The flight.</param>
    /// <param name="progress">The part of the flight that is over, from 0 to 1.</param>
    /// <param name="orbitKilometers">The height of the orbit.</param>
    /// <param name="at">The time of the positions.</param>
    public static IEnumerable<RocketPosition> Positions(Flight flight, double progress, int orbitKilometers, DateTimeOffset at)
    {
        var pad = Pads.Find(flight.Pad);
        if (progress < Separation)
        {
            var part = progress / Separation;
            yield return Position(Vehicle.Rocket, progress < LiftoffEnds ? FlightPhase.Liftoff : FlightPhase.Ascent, 100 * part * part, 80 * part * part, 2.5 * part);
            yield break;
        }

        if (flight.PayloadDeployedAt is null || progress < Deployment + 0.05)
        {
            var part = Math.Min(1, ( progress - Separation ) / ( Deployment - Separation ));
            yield return Position(
                Vehicle.Payload,
                part < 1 ? FlightPhase.Separation : FlightPhase.Deployment,
                100 + ( 1400 * part ),
                80 + ( ( orbitKilometers - 80 ) * part ),
                2.5 + ( 5.3 * part )
            );
        }

        if (flight.BoosterLostAt is null)
        {
            var part = Math.Min(1, ( progress - Separation ) / ( 1 - Separation ));
            // It coasts a little higher, turns around and comes back to a pad near the one it left.
            yield return Position(
                Vehicle.Booster,
                part < 1 ? FlightPhase.Descent : FlightPhase.Landed,
                100 - ( 90 * part ),
                ( 80 * ( 1 - part ) ) + ( 50 * Math.Sin(Math.PI * part) ),
                2.5 * ( 1 - part )
            );
        }

        RocketPosition Position(Vehicle vehicle, FlightPhase phase, double downrangeKilometers, double altitude, double velocity)
        {
            var heading = pad.HeadingDegrees * Math.PI / 180;
            var latitude = pad.Location.Y + ( downrangeKilometers * Math.Cos(heading) / KilometersPerDegree );
            var longitude = pad.Location.X + ( downrangeKilometers * Math.Sin(heading) / ( KilometersPerDegree * Math.Cos(pad.Location.Y * Math.PI / 180) ) );
            return new(flight.Id, flight.Mission, vehicle, phase, Math.Round(latitude, 5), Math.Round(longitude, 5), Math.Round(altitude, 2), Math.Round(velocity, 3), at);
        }
    }

    // A number from 0 to 1 that is always the same for a launch.
    private static double Roll(LaunchId launch, int offset)
    {
        Span<byte> bytes = stackalloc byte[16];
        launch.Value.TryWriteBytes(bytes);
        // A version 7 ID begins with its time, and ends with what is random.
        return BitConverter.ToUInt32(bytes[( 12 - offset )..]) / (double)uint.MaxValue;
    }
}
