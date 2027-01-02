using Rocket.Surgery.LaunchPad.Primitives;

namespace Showcase.Events;

/// <summary>A booster, as the factory that built it names it.</summary>
[StrongId<Guid>]
public readonly partial record struct BoosterId;

/// <summary>A payload, as the factory that built it names it.</summary>
[StrongId<Guid>]
public readonly partial record struct PayloadId;

/// <summary>A launch, as the launch site that planned it names it.</summary>
[StrongId<Guid>]
public readonly partial record struct LaunchId;
