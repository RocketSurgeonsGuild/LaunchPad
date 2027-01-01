using Rocket.Surgery.LaunchPad.Events;

namespace Sample.Events;

/// <summary>A ground station has the signal of a rocket.</summary>
/// <param name="LaunchId">The launch, as launch control knows it.</param>
/// <param name="Rocket">The name of the rocket.</param>
/// <param name="Station">The ground station that follows it.</param>
/// <param name="TrackedAt">When the station found the signal.</param>
[Event(Name = "rocket.tracked")]
public partial record RocketTracked(Guid LaunchId, string Rocket, string Station, DateTimeOffset TrackedAt);
