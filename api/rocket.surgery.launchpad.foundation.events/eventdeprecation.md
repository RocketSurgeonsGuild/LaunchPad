# EventDeprecation

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.683`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/eventing/src/Foundation.Events/EventDeprecation.cs)
- Implements: `IEquatable<EventDeprecation>`

Says that an event is deprecated: its type is `[Obsolete]`, and may have a `Foundation.DeprecatedAttribute` with its dates.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record EventDeprecation
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.EventDeprecation>
{
    // ...
}
```

## Constructors

- [EventDeprecation](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/constructors.md#constructor)

## Properties

- [Date](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/properties.md#date) : `string?` `get; init` -- The day the event is deprecated from, `yyyy-MM-dd`, at midnight UTC.
- [Link](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/properties.md#link) : `string?` `get; init` -- Where a reader learns about the deprecation and what replaces the event.
- [Message](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/properties.md#message) : `string?` `get; init` -- The message of the `[Obsolete]`.
- [Sunset](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/properties.md#sunset) : `string?` `get; init` -- The day the event is no longer sent, `yyyy-MM-dd`, at midnight UTC.

## Methods

- [<Clone>$](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/methods.md#clone) : [EventDeprecation](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation.md)
- [Equals(object?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(EventDeprecation?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/methods.md#equals-eventdeprecation) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(EventDeprecation?, EventDeprecation?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/methods.md#op-equality-eventdeprecation-eventdeprecation) : `bool` `static`
- [op_Inequality(EventDeprecation?, EventDeprecation?)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/methods.md#op-inequality-eventdeprecation-eventdeprecation) : `bool` `static`
- [ToString](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/eventdeprecation/methods.md#tostring) : `string` -- Returns a string that represents the current object.
