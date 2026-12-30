# Outcome

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1736`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events/Outcome.cs)
- Implements: `IUnion`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/done.md), [Retry](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/retry.md).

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

- [Outcome(Done)](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/outcome/constructors.md#constructor-done)
- [Outcome(Retry)](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/outcome/constructors.md#constructor-retry)
- [Outcome(Reject)](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/outcome/constructors.md#constructor-reject)

## Properties

- [Value](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events/outcome/properties.md#value) : `object?` `get`
