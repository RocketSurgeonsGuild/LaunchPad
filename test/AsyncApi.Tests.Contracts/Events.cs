using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;

namespace AsyncApi.Tests.Contracts
{
    /// <summary>A rocket left its pad.</summary>
    /// <param name="RocketId">The rocket.</param>
    /// <param name="Pad">The pad it left.</param>
    /// <param name="Window">The window it left in.</param>
    /// <param name="Crew">Who is on board, for a rocket with a crew.</param>
    [Event]
    public record RocketLaunched(Guid RocketId, string Pad, LaunchWindow Window, IReadOnlyList<Astronaut>? Crew);

    public enum LaunchWindow { Primary, Backup }

    public record Astronaut(string Name, DateOnly Born);

    /// <summary>The countdown stopped.</summary>
    [Event(Name = "countdown.held")]
    public record CountdownHeld(string Reason);

    public static class Rockets
    {
        /// <summary>A rocket flew for the last time.</summary>
        [Event]
        public record Retired(Guid RocketId);
    }

    /// <summary>How a mission ended.</summary>
    [Event]
    public readonly union MissionOutcome(Landed, Lost);

    // Weather has cases of the same names. [Event] gives each a name of its own in the application's JSON context, which has room for one type
    // of a name otherwise.
    [Event]
    public record Landed(string Site);

    /// <summary>A rocket did not come back: an event of its own too.</summary>
    [Event]
    public record Lost(string LastContact, int Altitude);

    /// <summary>A stage of the rocket, which can carry others.</summary>
    [Event]
    public record StageSeparated(string Name, IReadOnlyList<StageSeparated> Carries);

    /// <summary>The engines started.</summary>
    [Event]
    [Obsolete("Use RocketLaunched.")]
    [Deprecated("2026-01-31", Sunset = "2026-12-31", Link = "https://example.com/liftoff")]
    public record Liftoff(string Pad);

    /// <summary>A launch, with what came of the ones before it: unions in every place a member can have one.</summary>
    [Event]
    public record LaunchReviewed(
        MissionOutcome Outcome,
        MissionOutcome? Previous,
        IReadOnlyList<MissionOutcome> History,
        IReadOnlyDictionary<string, MissionOutcome> ByPad,
        [property: System.ComponentModel.Description("What the weather did.")] Weather.WeatherOutcome Weather,
        Inspection Inspection
    );

    /// <summary>A part of a rocket, which can hold others.</summary>
    [Event]
    public readonly union RocketPart(RocketStage, Payload);

    public record RocketStage(string Name, IReadOnlyList<RocketPart> Holds, RocketPart Top, RocketStage? Below);

    public record Payload(double Mass);

    /// <summary>Trucks on their way to the pad: a truck contains itself only through a union.</summary>
    [Event]
    public record ConvoyLeft(Truck Lead);

    public record Truck(Load Load);

    public readonly union Load(Crate, Tank);

    public record Crate(IReadOnlyList<Truck> Holds);

    public record Tank(int Litres);

    /// <summary>What the countdown does: a case without members, which leaves System.Text.Json's own schema without cases.</summary>
    [Event]
    public readonly union CountdownState(CountdownState.Running, CountdownState.Done, MissionOutcome)
    {
        public record Running(int Seconds);

        public record Done;
    }

    /// <summary>What an inspection found: cases that aren't objects.</summary>
    public readonly union Inspection(LaunchWindow, int, IReadOnlyList<MissionOutcome>);

    /// <summary>No host lists it.</summary>
    [Event]
    public record PadCleaned(string Pad);
}

namespace AsyncApi.Tests.Contracts.Weather
{
    /// <summary>The weather held the countdown: another type of the same name as an event of the launch.</summary>
    [Event(Name = "weather.held")]
    public record CountdownHeld(double WindSpeed);

    /// <summary>What the weather did to a launch: its cases have the names of those of a mission's outcome.</summary>
    [Event]
    public readonly union WeatherOutcome(Landed, Lost);

    [Event]
    public record Landed(double WindSpeed);

    [Event]
    public record Lost(string Storm);
}
