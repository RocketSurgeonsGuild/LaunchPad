using System.Text.Json.Serialization;

using Rocket.Surgery.LaunchPad.Events;

using Showcase.Archive.Received;

namespace Showcase.Archive;

/// <summary>A mission is over: the archive knows how it went and what became of the booster.</summary>
/// <param name="LaunchId">The launch.</param>
/// <param name="Outcome">How it went.</param>
/// <param name="Booster">What became of the booster.</param>
/// <param name="ClosedAt">When the archive closed its record.</param>
[Event(Name = "archive.mission-closed")]
public sealed partial record MissionClosed(Guid LaunchId, MissionOutcome Outcome, BoosterOutcome Booster, DateTimeOffset ClosedAt);

/// <summary>What the archive tells. It goes through the outbox, which a timer sends.</summary>
[EventHost(EventTransport.AzureServiceBus)]
[Sends<MissionClosed>]
public static partial class ArchiveEvents;

/// <summary>What the archive hears from the control room: a Service Bus trigger for each, on the subscription "archive".</summary>
[EventHost(EventTransport.AzureServiceBus, Subscription = "archive")]
[Receives<RocketLaunched>]
[Receives<RocketLost>]
[Receives<BoosterReturned>]
[Receives<BoosterLost>]
[Receives<PayloadDeployed>]
public static partial class ArchiveReceipts;

/// <summary>The JSON of the archive's events. LaunchPad serializes nothing through reflection, so each is declared here.</summary>
[JsonSerializable(typeof(MissionClosed))]
[JsonSerializable(typeof(RocketLaunched))]
[JsonSerializable(typeof(RocketLost))]
[JsonSerializable(typeof(BoosterReturned))]
[JsonSerializable(typeof(BoosterLost))]
[JsonSerializable(typeof(PayloadDeployed))]
internal sealed partial class ArchiveJsonContext : JsonSerializerContext;
