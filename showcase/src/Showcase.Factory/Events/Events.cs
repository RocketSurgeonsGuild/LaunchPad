using Rocket.Surgery.LaunchPad.Events;

namespace Showcase.Factory.Events;

/// <summary>The factory has finished a booster and sent it on its way to the launch site.</summary>
/// <param name="BoosterId">The booster.</param>
/// <param name="SerialNumber">The serial number on its hull.</param>
/// <param name="Engines">How many engines it has.</param>
/// <param name="CompletedAt">When it left the assembly line.</param>
/// <param name="ArrivesAt">When the transport reaches the launch site.</param>
[Event(Name = "factory.booster-completed")]
public partial record BoosterCompleted(BoosterId BoosterId, string SerialNumber, int Engines, DateTimeOffset CompletedAt, DateTimeOffset ArrivesAt);

/// <summary>The factory has finished a payload and sent it on its way to the launch site.</summary>
/// <param name="PayloadId">The payload.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Kind">What it is.</param>
/// <param name="MassKilograms">Its mass.</param>
/// <param name="CompletedAt">When it left the clean room.</param>
/// <param name="ArrivesAt">When the transport reaches the launch site.</param>
[Event(Name = "factory.payload-completed")]
public partial record PayloadCompleted(PayloadId PayloadId, string Name, PayloadKind Kind, int MassKilograms, DateTimeOffset CompletedAt, DateTimeOffset ArrivesAt);

/// <summary>What a payload is.</summary>
public enum PayloadKind
{
    /// <summary>A satellite that stays in orbit.</summary>
    Satellite,

    /// <summary>A probe that leaves it.</summary>
    Probe,

    /// <summary>Supplies for a station.</summary>
    Cargo,
}
