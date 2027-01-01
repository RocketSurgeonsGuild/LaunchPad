# OutboxBacklog

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-beta.751`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/eventing/src/Events.Producers/OutboxBacklog.cs)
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

- [OutboxBacklog(int, DateTimeOffset?, int)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/constructors.md#constructor-int-datetimeoffset-int) -- What is in an outbox at one moment.

## Properties

- [Oldest](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/properties.md#oldest) : `DateTimeOffset?` `get; init` -- When the event was published that is first in line, in UTC, or null when none waits.
- [Refused](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/properties.md#refused) : `int` `get; init` -- How many messages the broker refused. They are not among those that wait.
- [Waiting](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/properties.md#waiting) : `int` `get; init` -- How many messages wait to be sent.

## Methods

- [<Clone>$](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#clone) : [OutboxBacklog](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)
- [Deconstruct(int, DateTimeOffset?, int)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#deconstruct-int-datetimeoffset-int)
- [Equals(object?)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(OutboxBacklog?)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#equals-outboxbacklog) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [OldestAge(DateTimeOffset)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#oldestage-datetimeoffset) : `TimeSpan?` -- How long the event that is first in line has waited, or null when none waits.
- [op_Equality(OutboxBacklog?, OutboxBacklog?)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#op-equality-outboxbacklog-outboxbacklog) : `bool` `static`
- [op_Inequality(OutboxBacklog?, OutboxBacklog?)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#op-inequality-outboxbacklog-outboxbacklog) : `bool` `static`
- [ToString](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog/methods.md#tostring) : `string` -- Returns a string that represents the current object.
