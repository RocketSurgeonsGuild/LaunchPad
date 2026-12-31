# RejectReasons

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1581`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/eventing/src/Events.Consumers/RejectReasons.cs)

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

- [Invalid](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#invalid) : `string` `static` -- The event doesn't meet the rules of its validator.
- [Refused](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#refused) : `string` `static` -- A request the handler sent was refused, as its caller may not send it, or the event itself was. The handler let the `Foundation.NotAuthenticatedException` or `Foundation.NotAuthorizedException` through.
- [UnknownEvent](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#unknownevent) : `string` `static` -- The message carries another event than the one the subscription is for, or doesn't say which.
- [Unreadable](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#unreadable) : `string` `static` -- The body of the message is not the event as JSON.
