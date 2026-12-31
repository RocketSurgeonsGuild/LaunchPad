# RejectReasons

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.f6a0ddecaee78f6f48d5d3d98c410a19e34795f8/eventing/src/Events.Consumers/RejectReasons.cs)

The reasons LaunchPad itself rejects a received event for, before its handler sees it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class RejectReasons
{
    // ...
}
```

## Fields

- [Invalid](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#invalid) : `string` `static` -- The event doesn't meet the rules of its validator.
- [UnknownEvent](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#unknownevent) : `string` `static` -- The message carries another event than the one the subscription is for, or doesn't say which.
- [Unreadable](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#unreadable) : `string` `static` -- The body of the message is not the event as JSON.
