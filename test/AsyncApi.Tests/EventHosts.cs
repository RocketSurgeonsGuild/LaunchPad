using AsyncApi.Tests.Contracts;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;

namespace AsyncApi.Tests;

#pragma warning disable CS0618 // Liftoff is deprecated, and still sent.
/// <summary>What happens at the pad.</summary>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
[Sends<RocketLaunched>(Audience = ApiAudience.Public, Version = "2")]
[Sends<Liftoff>(Audience = ApiAudience.Public, Version = "2")]
[Sends<MissionOutcome>]
[Sends<CountdownHeld>]
[Sends<Contracts.Weather.CountdownHeld>]
public static partial class LaunchEvents;
#pragma warning restore CS0618

/// <summary>What the crew sees.</summary>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
[Sends<RocketLaunched>(Audience = ApiAudience.Private)]
[Sends<Rockets.Retired>]
[Sends<StageSeparated>]
public static partial class CrewEvents;

/// <summary>An event host the application doesn't map.</summary>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
[Sends<PadCleaned>(Audience = ApiAudience.Private)]
public static partial class ForgottenEvents;

/// <summary>What the pad's screens show.</summary>
[EventHost(EventTransport.SignalR, AllowAnonymous = true)]
[Sends<RocketLaunched>(Audience = ApiAudience.Private, Version = "3")]
[Sends<CountdownHeld>(Version = "3")]
[Sends<MissionOutcome>(Version = "3")]
public static partial class PadUpdates;

/// <summary>What the pad's log shows.</summary>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
[Sends<CountdownHeld>(Version = "3")]
public static partial class PadLogEvents;
