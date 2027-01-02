# InboxContents

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Consumers/InboxContents.cs)
- Implements: `IEquatable<InboxContents>`

What is in an inbox at one moment.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record InboxContents
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.InboxContents>
{
    // ...
}
```

## Constructors

- [InboxContents(int, DateTimeOffset?)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/constructors.md#constructor-int-datetimeoffset) -- What is in an inbox at one moment.

## Properties

- [Oldest](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/properties.md#oldest) : `DateTimeOffset?` `get; init` -- When the one was handled that is remembered the longest, in UTC, or null when there is none.
- [Remembered](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/properties.md#remembered) : `int` `get; init` -- How many events are remembered as handled.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/methods.md#clone) : [InboxContents](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md)
- [Deconstruct(int, DateTimeOffset?)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/methods.md#deconstruct-int-datetimeoffset)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(InboxContents?)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/methods.md#equals-inboxcontents) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [OldestAge(DateTimeOffset)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/methods.md#oldestage-datetimeoffset) : `TimeSpan?` -- How long ago the event was handled that is remembered the longest, or null when there is none.
- [op_Equality(InboxContents?, InboxContents?)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/methods.md#op-equality-inboxcontents-inboxcontents) : `bool` `static`
- [op_Inequality(InboxContents?, InboxContents?)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/methods.md#op-inequality-inboxcontents-inboxcontents) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers/inboxcontents/methods.md#tostring) : `string` -- Returns a string that represents the current object.
