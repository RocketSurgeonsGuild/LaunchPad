# EventListing

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1594`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/eventing/src/Foundation.Events/EventListing.cs)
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

- [EventListing](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/constructors.md#constructor)

## Properties

- [Address](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#address) : `string?` `get; init` -- Where the event goes when the host has no [EventHostMetadata.Route](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#route): the name of its topic, for one.
- [AddressBindings](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#addressbindings) : `string?` `get; init` -- What only the transport knows about the event's own [EventListing.Address](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#address), as the JSON of the document's `bindings`.
- [Bindings](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#bindings) : `string?` `get; init` -- What only the transport knows about how the event is sent or received, as the JSON of the document's `bindings`: `{"x-servicebus":{"subscription":"billing"}}`.
- [Deprecation](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#deprecation) : [EventDeprecation?](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventdeprecation.md) `get; init` -- Set when the event's type is `[Obsolete]`.
- [Description](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#description) : `string?` `get; init` -- What the event says: the summary of its type's documentation.
- [Direction](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#direction) : [EventDirection](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventdirection.md) `get; init` -- Whether the application sends the event over the host, or receives it.
- [DocumentName](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#documentname) : `string` `get; init` -- The document of the audience and version the event has on this host, named as an operation's OpenAPI document is: `internal`, `public-v2`.
- [EventType](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#eventtype) : `Type` `get; init` -- The event's type.
- [Headers](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#headers) : `string?` `get; init` -- What travels beside the event, as a JSON schema whose properties are the headers: the CloudEvents attributes, for one.
- [MessageBindings](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#messagebindings) : `string?` `get; init` -- What only the transport knows about the message that carries the event, as the JSON of the document's `bindings`: `{"x-sse":{"event":"RocketLaunched"}}`.
- [Name](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#name) : `string` `get; init` -- The event's name on the wire.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/methods.md#clone) : [EventListing](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting.md)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(EventListing?)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/methods.md#equals-eventlisting) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(EventListing?, EventListing?)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/methods.md#op-equality-eventlisting-eventlisting) : `bool` `static`
- [op_Inequality(EventListing?, EventListing?)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/methods.md#op-inequality-eventlisting-eventlisting) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/eventlisting/methods.md#tostring) : `string` -- Returns a string that represents the current object.
