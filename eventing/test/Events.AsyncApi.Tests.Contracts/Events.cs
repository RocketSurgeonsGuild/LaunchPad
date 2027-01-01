using System.ComponentModel;
using System.Text.Json.Serialization;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Primitives;

using Range = System.ComponentModel.DataAnnotations.RangeAttribute;

namespace Events.AsyncApi.Tests.Contracts
{
    /// <summary>A rocket left its pad.</summary>
    /// <param name="RocketId">The rocket.</param>
    /// <param name="Pad">The pad it left.</param>
    /// <param name="Window">The window it left in.</param>
    /// <param name="Crew">Who is on board, for a rocket with a crew.</param>
    [Event]
    public partial record RocketLaunched(Guid RocketId, string Pad, LaunchWindow Window, IReadOnlyList<Astronaut>? Crew);

    public enum LaunchWindow { Primary, Backup }

    public record Astronaut(string Name, DateOnly Born);

    /// <summary>The countdown stopped.</summary>
    [Event(Name = "countdown.held")]
    public partial record CountdownHeld(string Reason);

    public static partial class Rockets
    {
        /// <summary>A rocket flew for the last time.</summary>
        [Event]
        public partial record Retired(Guid RocketId);
    }

    /// <summary>How a mission ended.</summary>
    [Event]
    public readonly partial union MissionOutcome(Landed, Lost);

    // Weather has cases of the same names. [Event] gives each a name of its own in the application's JSON context, which has room for one type
    // of a name otherwise.
    [Event]
    public partial record Landed(string Site);

    /// <summary>A rocket did not come back: an event of its own too.</summary>
    [Event]
    public partial record Lost(string LastContact, int Altitude);

    /// <summary>A stage of the rocket, which can carry others.</summary>
    [Event]
    public partial record StageSeparated(string Name, IReadOnlyList<StageSeparated> Carries);

    /// <summary>The engines started.</summary>
    [Event]
    [Obsolete("Use RocketLaunched.")]
    [Deprecated("2026-01-31", Sunset = "2026-12-31", Link = "https://example.com/liftoff")]
    public partial record Liftoff(string Pad);

    /// <summary>A launch, with what came of the ones before it: unions in every place a member can have one.</summary>
    [Event]
    public partial record LaunchReviewed(
        MissionOutcome Outcome,
        MissionOutcome? Previous,
        IReadOnlyList<MissionOutcome> History,
        IReadOnlyDictionary<string, MissionOutcome> ByPad,
        [property: Description("What the weather did.")] Weather.WeatherOutcome Weather,
        Inspection Inspection
    );

    /// <summary>A part of a rocket, which can hold others.</summary>
    [Event]
    public readonly partial union RocketPart(RocketStage, Payload);

    public record RocketStage(string Name, IReadOnlyList<RocketPart> Holds, RocketPart Top, RocketStage? Below);

    public record Payload(double Mass);

    /// <summary>Trucks on their way to the pad: a truck contains itself only through a union.</summary>
    [Event]
    public partial record ConvoyLeft(Truck Lead);

    public record Truck(Load Load);

    public readonly union Load(Crate, Tank);

    public record Crate(IReadOnlyList<Truck> Holds);

    public record Tank(int Litres);

    /// <summary>What the countdown does: a case without members, which leaves System.Text.Json's own schema without cases.</summary>
    [Event]
    public readonly partial union CountdownState(CountdownState.Running, CountdownState.Done, MissionOutcome)
    {
        public record Running(int Seconds);

        public record Done;
    }

    /// <summary>What an inspection found: cases that aren't objects.</summary>
    public readonly union Inspection(LaunchWindow, int, IReadOnlyList<MissionOutcome>);

    /// <summary>A launch and everything around it: types with a name, and values without one, in every place a member can have them.</summary>
    [Event]
    public partial record LaunchPlanned(
        PadCode Pad,
        PadCode? Spare,
        LaunchWindow Window,
        LaunchWindow? Fallback,
        [property: Description("Who leads the flight.")] Pilot Commander,
        Pilot? Reserve,
        IReadOnlyList<Pilot> Crew,
        IReadOnlyDictionary<string, Pilot> Seats,
        Vessel Vessel,
        IReadOnlyList<Vessel> Escorts,
        Vessel.Tug Tug,
        ISignal Signal,
        [property: Description("How it is ranked."), Range(1, 5), DefaultValue(Rank.Second)] Rank? Rank,
        [property: JsonConverter(typeof(JsonStringEnumConverter<Rank>))] Rank RankName,
        Step First,
        MissionOutcome? Previous,
        Delay? Delay,
        DateOnly Day,
        IReadOnlyList<string> Notes,
        Uri? Stream
    );

    /// <summary>The code of a pad.</summary>
    [StringPrimitive]
    [MaxLength(4)]
    public readonly partial record struct PadCode;

    /// <summary>How long it waits: in minutes, when that is known, or until something is there.</summary>
    public readonly union Delay(int?, Station);

    public record Pilot(string Name, Station Station);

    public record Station(string City);

    [JsonConverter(typeof(JsonNumberEnumConverter<Rank>))]
    public enum Rank { First = 1, Second = 2 }

    [JsonDerivedType(typeof(Barge), "barge")]
    [JsonDerivedType(typeof(Tug), "tug")]
    public abstract record Vessel
    {
        public record Barge(double Length, Station Harbour) : Vessel;

        public record Tug(Vessel? Tows, Tug? Behind) : Vessel;
    }

    // A relay contains itself only as a type derived from another, never as itself.
    [JsonDerivedType(typeof(Relay), "relay")]
    public interface ISignal;

    [JsonDerivedType(typeof(Relay), "relay")]
    public interface ISource;

    public record Relay(ISource? From) : ISignal, ISource;

    public record Step(string Name, [property: Description("What comes after it.")] Step? Next);

    /// <summary>No host lists it.</summary>
    [Event]
    public partial record PadCleaned(string Pad);
}

namespace Events.AsyncApi.Tests.Contracts.Weather
{
    /// <summary>The weather held the countdown: another type of the same name as an event of the launch.</summary>
    [Event(Name = "weather.held")]
    public partial record CountdownHeld(double WindSpeed);

    /// <summary>What the weather did to a launch: its cases have the names of those of a mission's outcome.</summary>
    [Event]
    public readonly partial union WeatherOutcome(Landed, Lost);

    [Event]
    public partial record Landed(double WindSpeed);

    [Event]
    public partial record Lost(string Storm);
}
