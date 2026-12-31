using Events.AsyncApi.Tests.Contracts;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;

namespace Events.AsyncApi.Tests;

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

/// <summary>Events that are unions, or have one inside.</summary>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
[Sends<LaunchReviewed>(Version = "4")]
[Sends<RocketPart>(Version = "4")]
[Sends<ConvoyLeft>(Version = "4")]
[Sends<CountdownState>(Version = "4")]
[Sends<Contracts.Weather.WeatherOutcome>(Version = "4")]
[Sends<Lost>(Version = "4")]
public static partial class UnionEvents;

/// <summary>An event with a type in every place.</summary>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
[Sends<LaunchPlanned>(Version = "5")]
public static partial class PlanEvents;
