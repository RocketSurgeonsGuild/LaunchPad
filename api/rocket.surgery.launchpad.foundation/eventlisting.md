# EventListing

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.599`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.113d8bea24446fb59ee42f42fe9aa59b09d7a466/src/Foundation/Events/EventListing.cs)
- Implements: `IEquatable<EventListing>`

An event as one event host lists it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed record EventListing
    : System.IEquatable<Rocket.Surgery.LaunchPad.Events.EventListing>
{
    // ...
}
```

## Constructors

- [EventListing](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/constructors.md#constructor)

## Properties

- [DocumentName](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/properties.md#documentname) : `string` `get; init` -- The document of the audience and version the event has on this host, named as an operation's OpenAPI document is: `internal`, `public-v2`.
- [EventType](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/properties.md#eventtype) : `Type` `get; init` -- The event's type.
- [Name](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/properties.md#name) : `string` `get; init` -- The event's name on the wire.

## Methods

- [<Clone>$](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#clone) : [EventListing](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting.md)
- [Equals(object?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(EventListing?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#equals-eventlisting) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(EventListing?, EventListing?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#op-equality-eventlisting-eventlisting) : `bool` `static`
- [op_Inequality(EventListing?, EventListing?)](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#op-inequality-eventlisting-eventlisting) : `bool` `static`
- [ToString](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#tostring) : `string` -- Returns a string that represents the current object.
