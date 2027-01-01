# OutboxBacklog

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1598`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Producers/OutboxBacklog.cs)
- Implements: `IEquatable<OutboxBacklog>`

What is in an outbox at one moment.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record OutboxBacklog
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.OutboxBacklog>
{
    // ...
}
```

## Constructors

- [OutboxBacklog(int, DateTimeOffset?, int)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/constructors.md#constructor-int-datetimeoffset-int) -- What is in an outbox at one moment.

## Properties

- [Oldest](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/properties.md#oldest) : `DateTimeOffset?` `get; init` -- When the event was published that is first in line, in UTC, or null when none waits.
- [Refused](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/properties.md#refused) : `int` `get; init` -- How many messages the broker refused. They are not among those that wait.
- [Waiting](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/properties.md#waiting) : `int` `get; init` -- How many messages wait to be sent.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#clone) : [OutboxBacklog](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)
- [Deconstruct(int, DateTimeOffset?, int)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#deconstruct-int-datetimeoffset-int)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(OutboxBacklog?)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#equals-outboxbacklog) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [OldestAge(DateTimeOffset)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#oldestage-datetimeoffset) : `TimeSpan?` -- How long the event that is first in line has waited, or null when none waits.
- [op_Equality(OutboxBacklog?, OutboxBacklog?)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#op-equality-outboxbacklog-outboxbacklog) : `bool` `static`
- [op_Inequality(OutboxBacklog?, OutboxBacklog?)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#op-inequality-outboxbacklog-outboxbacklog) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#tostring) : `string` -- Returns a string that represents the current object.
