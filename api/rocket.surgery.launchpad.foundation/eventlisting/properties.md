# EventListing Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventListing](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventlisting.md)
- Kind: `Properties`
- Members: `3`

An event as one event host lists it.

<a id="documentname"></a>

## DocumentName

- Name: `DocumentName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.113d8bea24446fb59ee42f42fe9aa59b09d7a466/src/Foundation/Events/EventListing.cs)

The document of the audience and version the event has on this host, named as an operation's OpenAPI document is: `internal`, `public-v2`.

```csharp
public string DocumentName { get; init; }
```

<a id="eventtype"></a>

## EventType

- Name: `EventType`
- Modifiers: `get; init`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.113d8bea24446fb59ee42f42fe9aa59b09d7a466/src/Foundation/Events/EventListing.cs)

The event's type.

```csharp
public Type EventType { get; init; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.113d8bea24446fb59ee42f42fe9aa59b09d7a466/src/Foundation/Events/EventListing.cs)

The event's name on the wire.

```csharp
public string Name { get; init; }
```
