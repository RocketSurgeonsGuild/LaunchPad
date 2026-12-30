# Retry

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.683`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/eventing/src/Foundation.Events/Outcome.cs)
- Implements: `IEquatable<Retry>`

The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record Retry
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.Retry>
{
    // ...
}
```

## Constructors

- [Retry(TimeSpan?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/constructors.md#constructor-timespan) -- The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

## Properties

- [Delay](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/properties.md#delay) : `TimeSpan?` `get; init` -- How long to wait before that. Without one the wait grows with each delivery. A transport has a longest delay, and waits no longer than that.
- [Reason](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/properties.md#reason) : `string?` `get; init` -- Why the event could not be handled, which is logged and kept with the message.

## Methods

- [<Clone>$](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/methods.md#clone) : [Retry](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry.md)
- [Deconstruct(TimeSpan?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/methods.md#deconstruct-timespan)
- [Equals(object?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(Retry?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/methods.md#equals-retry) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(Retry?, Retry?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/methods.md#op-equality-retry-retry) : `bool` `static`
- [op_Inequality(Retry?, Retry?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/methods.md#op-inequality-retry-retry) : `bool` `static`
- [ToString](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/retry/methods.md#tostring) : `string` -- Returns a string that represents the current object.
