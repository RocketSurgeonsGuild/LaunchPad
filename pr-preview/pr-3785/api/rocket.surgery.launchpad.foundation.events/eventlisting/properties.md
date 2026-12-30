# EventListing Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventListing](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/eventlisting.md)
- Kind: `Properties`
- Members: `11`

An event as one event host lists it.

<a id="address"></a>

## Address

- Name: `Address`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

Where the event goes when the host has no [EventHostMetadata.Route](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/eventhostmetadata/properties.md#route): the name of its topic, for one.

```csharp
public string? Address { get; init; }
```

<a id="addressbindings"></a>

## AddressBindings

- Name: `AddressBindings`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

What only the transport knows about the event's own [EventListing.Address](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/eventlisting/properties.md#address), as the JSON of the document's `bindings`.

```csharp
public string? AddressBindings { get; init; }
```

<a id="bindings"></a>

## Bindings

- Name: `Bindings`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

What only the transport knows about how the event is sent or received, as the JSON of the document's `bindings`: `{"x-servicebus":{"subscription":"billing"}}`.

```csharp
public string? Bindings { get; init; }
```

<a id="deprecation"></a>

## Deprecation

- Name: `Deprecation`
- Modifiers: `nullable` `get; init`
- Returns: [EventDeprecation?](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/eventdeprecation.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

Set when the event's type is `[Obsolete]`.

```csharp
public EventDeprecation? Deprecation { get; init; }
```

<a id="description"></a>

## Description

- Name: `Description`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

What the event says: the summary of its type's documentation.

```csharp
public string? Description { get; init; }
```

<a id="direction"></a>

## Direction

- Name: `Direction`
- Modifiers: `get; init`
- Returns: [EventDirection](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/eventdirection.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

Whether the application sends the event over the host, or receives it.

```csharp
public EventDirection Direction { get; init; }
```

<a id="documentname"></a>

## DocumentName

- Name: `DocumentName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

The document of the audience and version the event has on this host, named as an operation's OpenAPI document is: `internal`, `public-v2`.

```csharp
public string DocumentName { get; init; }
```

<a id="eventtype"></a>

## EventType

- Name: `EventType`
- Modifiers: `get; init`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

The event's type.

```csharp
public Type EventType { get; init; }
```

<a id="headers"></a>

## Headers

- Name: `Headers`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

What travels beside the event, as a JSON schema whose properties are the headers: the CloudEvents attributes, for one.

```csharp
public string? Headers { get; init; }
```

<a id="messagebindings"></a>

## MessageBindings

- Name: `MessageBindings`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

What only the transport knows about the message that carries the event, as the JSON of the document's `bindings`: `{"x-sse":{"event":"RocketLaunched"}}`.

```csharp
public string? MessageBindings { get; init; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.6f88f27053b5eeecc9a22550b4cdf95d4cdc06f5/eventing/src/Foundation.Events/EventListing.cs)

The event's name on the wire.

```csharp
public string Name { get; init; }
```
