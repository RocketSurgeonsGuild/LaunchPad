using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Showcase.ControlRoom;

/// <summary>How a flight goes. The defaults are those of a demonstration: a minute from the pad to the landing.</summary>
[Validate]
public sealed class ControlRoomOptions
{
    /// <summary>How often the flight director looks at the flights, and how often a rocket says where it is.</summary>
    public TimeSpan Tick { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>How long a flight takes, from the pad to the booster's landing.</summary>
    public TimeSpan FlightTime { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>How likely a rocket is lost on its way up, from 0 to 1.</summary>
    [InclusiveBetween(0d, 1d)]
    public double LossChance { get; set; } = 0.1;

    /// <summary>How likely a booster misses its landing, from 0 to 1.</summary>
    [InclusiveBetween(0d, 1d)]
    public double LandingFailureChance { get; set; } = 0.15;

    /// <summary>The height of the orbit a payload is released in.</summary>
    [GreaterThan(0)]
    public int OrbitKilometers { get; set; } = 400;
}
