# Outcome

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1577`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/eventing/src/Events.Consumers/Outcome.cs)
- Implements: `IUnion`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/done.md), [Retry](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/retry.md), but for a refusal, which means [Reject](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/reject.md) ( [RejectReasons.Refused](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/rejectreasons/fields.md#refused)).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed readonly struct Outcome
    : System.Runtime.CompilerServices.IUnion
{
    // ...
}
```

## Constructors

- [Outcome(Done)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/outcome/constructors.md#constructor-done)
- [Outcome(Retry)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/outcome/constructors.md#constructor-retry)
- [Outcome(Reject)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/outcome/constructors.md#constructor-reject)

## Properties

- [Value](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers/outcome/properties.md#value) : `object?` `get`
