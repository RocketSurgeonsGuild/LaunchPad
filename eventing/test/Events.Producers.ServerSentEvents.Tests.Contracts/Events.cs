using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.ServerSentEvents.Tests.Contracts;

/// <summary>An event with the name of its type.</summary>
[Event]
public record RocketLaunched(Guid RocketId, string Pad, LaunchWindow Window);

public enum LaunchWindow { Primary, Backup }

/// <summary>An event with a name of its own.</summary>
[Event(Name = "countdown.held")]
public record CountdownHeld(string Reason);

public static class Rockets
{
    /// <summary>An event nested in another type, which its name has in front.</summary>
    [Event]
    public record Retired(Guid RocketId);
}

/// <summary>An event that is one of several.</summary>
[Event]
public readonly union MissionOutcome(Landed, Lost);

public record Landed(string Site);

public record Lost(string LastContact);

/// <summary>An event with other types inside it.</summary>
[Event]
public record CrewAssigned(Astronaut Commander, IReadOnlyList<Astronaut> Crew, LaunchWindow? Window);

public record Astronaut(string Name);

/// <summary>An event no event host lists.</summary>
[Event]
public record PadCleaned(string Pad);
