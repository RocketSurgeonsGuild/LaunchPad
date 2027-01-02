using Rocket.Surgery.LaunchPad.Primitives;

namespace Showcase.Factory;

// The IDs are the factory's own types. Another service that gets one in an event has it as the value it is on the wire, a UUID, and makes its own
// ID of it.

/// <summary>A booster.</summary>
[StrongId<Guid>]
public readonly partial record struct BoosterId;

/// <summary>A payload.</summary>
[StrongId<Guid>]
public readonly partial record struct PayloadId;
