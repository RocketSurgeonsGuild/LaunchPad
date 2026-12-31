# Outcome

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1777`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/eventing/src/Events.Consumers/Outcome.cs)
- Implements: `IUnion`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers/done.md), [Retry](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers/retry.md).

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

- [Outcome(Done)](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers/outcome/constructors.md#constructor-done)
- [Outcome(Retry)](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers/outcome/constructors.md#constructor-retry)
- [Outcome(Reject)](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers/outcome/constructors.md#constructor-reject)

## Properties

- [Value](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers/outcome/properties.md#value) : `object?` `get`
