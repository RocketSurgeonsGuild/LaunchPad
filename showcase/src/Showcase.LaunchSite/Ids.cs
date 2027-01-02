using Rocket.Surgery.LaunchPad.Primitives;

namespace Showcase.LaunchSite;

// The IDs are the launch site's own types. Another service that gets one in an event has it as the value it is on the wire, a UUID, and makes its own
// ID of it.

/// <summary>A booster.</summary>
[StrongId<Guid>]
public readonly partial record struct BoosterId;

/// <summary>A payload.</summary>
[StrongId<Guid>]
public readonly partial record struct PayloadId;

/// <summary>A launch.</summary>
/// <remarks>
///     It says that it is parsable, which the part LaunchPad.Primitives writes makes true: the launch site's endpoints have it in their routes, and
///     the generator that writes them can't see what another generator adds to a type of the same project (LPAD1007).
/// </remarks>
[StrongId<Guid>]
public readonly partial record struct LaunchId : IParsable<LaunchId>;
