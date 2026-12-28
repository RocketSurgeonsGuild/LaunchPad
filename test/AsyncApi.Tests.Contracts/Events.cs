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

    public record Landed(string Site);

    public record Lost(string LastContact, int Altitude);

    /// <summary>A stage of the rocket, which can carry others.</summary>
    [Event]
    public record StageSeparated(string Name, IReadOnlyList<StageSeparated> Carries);

    /// <summary>The engines started.</summary>
    [Event]
    [Obsolete("Use RocketLaunched.")]
    [Deprecated("2026-01-31", Sunset = "2026-12-31", Link = "https://example.com/liftoff")]
    public record Liftoff(string Pad);

    /// <summary>No host lists it.</summary>
    [Event]
    public record PadCleaned(string Pad);
}

namespace AsyncApi.Tests.Contracts.Weather
{
    /// <summary>The weather held the countdown: another type of the same name as an event of the launch.</summary>
    [Event(Name = "weather.held")]
    public record CountdownHeld(double WindSpeed);
}
