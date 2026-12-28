# EventListing Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3538/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventListing](/LaunchPad/pr-preview/pr-3538/api/rocket.surgery.launchpad.foundation/eventlisting.md)
- Kind: `Properties`
- Members: `3`

An event as one event host lists it.

<a id="documentname"></a>

## DocumentName

- Name: `DocumentName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3538-merge.Sha.19daf0489b91c128382b98f83bc8e875db8e93c6/src/Foundation/Events/EventListing.cs)

The document of the audience and version the event has on this host, named as an operation's OpenAPI document is: `internal`, `public-v2`.

```csharp
public string DocumentName { get; init; }
```

<a id="eventtype"></a>

## EventType

- Name: `EventType`
- Modifiers: `get; init`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3538-merge.Sha.19daf0489b91c128382b98f83bc8e875db8e93c6/src/Foundation/Events/EventListing.cs)

The event's type.

```csharp
public Type EventType { get; init; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3538-merge.Sha.19daf0489b91c128382b98f83bc8e875db8e93c6/src/Foundation/Events/EventListing.cs)

The event's name on the wire.

```csharp
public string Name { get; init; }
```
