# RejectReasons

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-beta.756`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.5c411190f96da11015781f9228e881f95e141928/eventing/src/Events.Consumers/RejectReasons.cs)

The reasons LaunchPad itself rejects a received event for.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class RejectReasons
{
    // ...
}
```

## Fields

- [Invalid](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#invalid) : `string` `static` -- The event doesn't meet the rules of its validator.
- [Refused](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#refused) : `string` `static` -- A request the handler sent was refused, as its caller may not send it, or the event itself was. The handler let the `Foundation.NotAuthenticatedException` or `Foundation.NotAuthorizedException` through.
- [UnknownEvent](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#unknownevent) : `string` `static` -- The message carries another event than the one the subscription is for, or doesn't say which.
- [Unreadable](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#unreadable) : `string` `static` -- The body of the message is not the event as JSON.
