# EventListing Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventListing](/LaunchPad/pr-preview/pr-3539/api/rocket.surgery.launchpad.foundation/eventlisting.md)
- Kind: `Properties`
- Members: `3`

An event as one event host lists it.

<a id="documentname"></a>

## DocumentName

- Name: `DocumentName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3539-merge.Sha.9aa858b4ff85d6c86ebbe6371a9adac3d47bd4b1/src/Foundation/Events/EventListing.cs)

The document of the audience and version the event has on this host, named as an operation's OpenAPI document is: `internal`, `public-v2`.

```csharp
public string DocumentName { get; init; }
```

<a id="eventtype"></a>

## EventType

- Name: `EventType`
- Modifiers: `get; init`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3539-merge.Sha.9aa858b4ff85d6c86ebbe6371a9adac3d47bd4b1/src/Foundation/Events/EventListing.cs)

The event's type.

```csharp
public Type EventType { get; init; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3539-merge.Sha.9aa858b4ff85d6c86ebbe6371a9adac3d47bd4b1/src/Foundation/Events/EventListing.cs)

The event's name on the wire.

```csharp
public string Name { get; init; }
```
