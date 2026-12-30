# RejectReasons

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1717`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/eventing/src/Events/RejectReasons.cs)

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

- [Invalid](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/rejectreasons/fields.md#invalid) : `string` `static` -- The event doesn't meet the rules of its validator.
- [UnknownEvent](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/rejectreasons/fields.md#unknownevent) : `string` `static` -- The message carries another event than the one the subscription is for, or doesn't say which.
- [Unreadable](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/rejectreasons/fields.md#unreadable) : `string` `static` -- The body of the message is not the event as JSON.
