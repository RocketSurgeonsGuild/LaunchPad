# Retry

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1581`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/eventing/src/Events.Consumers/Outcome.cs)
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

- [Retry(TimeSpan?)](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/constructors.md#constructor-timespan) -- The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

## Properties

- [Delay](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/properties.md#delay) : `TimeSpan?` `get; init` -- How long to wait before that. Without one the wait grows with each delivery. A transport has a longest delay, and waits no longer than that.
- [Reason](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/properties.md#reason) : `string?` `get; init` -- Why the event could not be handled, which is logged and kept with the message.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/methods.md#clone) : [Retry](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry.md)
- [Deconstruct(TimeSpan?)](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/methods.md#deconstruct-timespan)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(Retry?)](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/methods.md#equals-retry) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(Retry?, Retry?)](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/methods.md#op-equality-retry-retry) : `bool` `static`
- [op_Inequality(Retry?, Retry?)](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/methods.md#op-inequality-retry-retry) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.events.consumers/retry/methods.md#tostring) : `string` -- Returns a string that represents the current object.
