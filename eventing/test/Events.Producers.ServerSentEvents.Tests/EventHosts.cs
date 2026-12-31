using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.AspNetCore.Builder;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.ServerSentEvents.Tests;

/// <summary>For the clients that pass a policy.</summary>
[EventHost(EventTransport.ServerSentEvents, Policy = [Application.LaunchControl])]
[Sends<RocketLaunched>(Audience = ApiAudience.Public, Version = "2")]
[Sends<MissionOutcome>]
public static partial class LaunchEvents;

/// <summary>Says nothing about who may connect, so it is for every authenticated user. It sends one of LaunchEvents' events too.</summary>
[EventHost(EventTransport.ServerSentEvents)]
[Sends<RocketLaunched>(Audience = ApiAudience.Private)]
[Sends<Rockets.Retired>]
public static partial class CrewEvents;

/// <summary>For everyone, on a route of its own.</summary>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true, RoutePrefix = "live", Group = "countdown")]
[Sends<CountdownHeld>]
public static partial class PublicEvents
{
    static partial void ConfigureEndpoint(IEndpointConventionBuilder endpoint) => endpoint.WithMetadata("customised");
}

/// <summary>For the users of a scheme that have one of two roles.</summary>
[EventHost(EventTransport.ServerSentEvents, Roles = ["director", "engineer"], AuthenticationSchemes = [Application.Scheme])]
[Sends<CountdownHeld>]
public static partial class StaffEvents;
