using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;

using Sample.Events;

namespace Sample.Tracking;

/// <summary>What the ground stations tell whoever has the tracking page open.</summary>
/// <remarks>Anyone may watch. A host that says nothing asks for an authenticated user.</remarks>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
[Sends<RocketTracked>(Audience = ApiAudience.Public, Version = "1.0")]
public static partial class TrackingEvents;
