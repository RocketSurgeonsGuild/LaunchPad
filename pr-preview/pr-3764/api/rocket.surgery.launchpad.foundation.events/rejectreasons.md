# RejectReasons

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1519`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/eventing/src/Foundation.Events/RejectReasons.cs)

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

- [Invalid](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/rejectreasons/fields.md#invalid) : `string` `static` -- The event doesn't meet the rules of its validator.
- [UnknownEvent](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/rejectreasons/fields.md#unknownevent) : `string` `static` -- The message carries another event than the one the subscription is for, or doesn't say which.
- [Unreadable](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.events/rejectreasons/fields.md#unreadable) : `string` `static` -- The body of the message is not the event as JSON.
