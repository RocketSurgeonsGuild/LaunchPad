# Outcome

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1586`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3708-merge.Sha.36dddf034920cb443b84d1c6ee411d272e9d36e3/eventing/src/Foundation.Events/Outcome.cs)
- Implements: `IUnion`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/done.md), [Retry](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/retry.md) or [Reject](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/reject.md). A handler that throws means [Retry](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/retry.md).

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

- [Outcome(Done)](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/outcome/constructors.md#constructor-done)
- [Outcome(Retry)](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/outcome/constructors.md#constructor-retry)
- [Outcome(Reject)](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/outcome/constructors.md#constructor-reject)

## Properties

- [Value](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.events/outcome/properties.md#value) : `object?` `get`
