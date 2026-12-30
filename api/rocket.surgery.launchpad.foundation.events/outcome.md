# Outcome

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.659`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.4b0982dd59cf96ac5c7c737b910d0610262bbca3/src/Foundation.Events/Outcome.cs)
- Implements: `IUnion`

What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/done.md), [Retry](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry.md) or [Reject](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/reject.md). A handler that throws means [Retry](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry.md).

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

- [Outcome(Done)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outcome/constructors.md#constructor-done)
- [Outcome(Retry)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outcome/constructors.md#constructor-retry)
- [Outcome(Reject)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outcome/constructors.md#constructor-reject)

## Properties

- [Value](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outcome/properties.md#value) : `object?` `get`
