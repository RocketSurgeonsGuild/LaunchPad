# EventListing

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1427`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3518-merge.Sha.db69ac69f45c913470419e0c319a000abcdd8573/src/Foundation/Events/EventListing.cs)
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

- [EventListing](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/constructors.md#constructor)

## Properties

- [DocumentName](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/properties.md#documentname) : `string` `get; init` -- The document of the audience and version the event has on this host, named as an operation's OpenAPI document is: `internal`, `public-v2`.
- [EventType](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/properties.md#eventtype) : `Type` `get; init` -- The event's type.
- [Name](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/properties.md#name) : `string` `get; init` -- The event's name on the wire.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#clone) : [EventListing](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting.md)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(EventListing?)](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#equals-eventlisting) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(EventListing?, EventListing?)](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#op-equality-eventlisting-eventlisting) : `bool` `static`
- [op_Inequality(EventListing?, EventListing?)](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#op-inequality-eventlisting-eventlisting) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3518/api/rocket.surgery.launchpad.foundation/eventlisting/methods.md#tostring) : `string` -- Returns a string that represents the current object.
