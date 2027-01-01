using Rocket.Surgery.LaunchPad.Events;

namespace Sample.Events;

/// <summary>A rocket has left its pad.</summary>
/// <param name="LaunchId">The launch, as launch control knows it.</param>
/// <param name="Rocket">The name of the rocket.</param>
/// <param name="Pad">The pad it left.</param>
/// <param name="LaunchedAt">When it left the pad.</param>
[Event(Name = "rocket.launched")]
public partial record RocketLaunched(Guid LaunchId, string Rocket, string Pad, DateTimeOffset LaunchedAt);
