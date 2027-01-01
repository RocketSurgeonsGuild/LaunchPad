using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.ServerSentEvents.Tests.Contracts;

/// <summary>An event with the name of its type.</summary>
[Event]
public partial record RocketLaunched(Guid RocketId, string Pad, LaunchWindow Window);

public enum LaunchWindow { Primary, Backup }

/// <summary>An event with a name of its own.</summary>
[Event(Name = "countdown.held")]
public partial record CountdownHeld(string Reason);

public static partial class Rockets
{
    /// <summary>An event nested in another type, which its name has in front.</summary>
    [Event]
    public partial record Retired(Guid RocketId);
}

/// <summary>An event that is one of several.</summary>
[Event]
public readonly partial union MissionOutcome(Landed, Lost);

public record Landed(string Site);

public record Lost(string LastContact);

/// <summary>An event with other types inside it.</summary>
[Event]
public partial record CrewAssigned(Astronaut Commander, IReadOnlyList<Astronaut> Crew, LaunchWindow? Window);

public record Astronaut(string Name);

/// <summary>An event no event host lists.</summary>
[Event]
public partial record PadCleaned(string Pad);
