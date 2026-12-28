# EventDeprecation Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventDeprecation](/LaunchPad/api/rocket.surgery.launchpad.foundation/eventdeprecation.md)
- Kind: `Properties`
- Members: `4`

Says that an event is deprecated: its type is `[Obsolete]`, and may have a [DeprecatedAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/deprecatedattribute.md) with its dates.

<a id="date"></a>

## Date

- Name: `Date`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.c309df2b387375ac2a6c14214520ec285c6289c4/src/Foundation/Events/EventDeprecation.cs)

The day the event is deprecated from, `yyyy-MM-dd`, at midnight UTC.

```csharp
public string? Date { get; init; }
```

<a id="link"></a>

## Link

- Name: `Link`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.c309df2b387375ac2a6c14214520ec285c6289c4/src/Foundation/Events/EventDeprecation.cs)

Where a reader learns about the deprecation and what replaces the event.

```csharp
public string? Link { get; init; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.c309df2b387375ac2a6c14214520ec285c6289c4/src/Foundation/Events/EventDeprecation.cs)

The message of the `[Obsolete]`.

```csharp
public string? Message { get; init; }
```

<a id="sunset"></a>

## Sunset

- Name: `Sunset`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.c309df2b387375ac2a6c14214520ec285c6289c4/src/Foundation/Events/EventDeprecation.cs)

The day the event is no longer sent, `yyyy-MM-dd`, at midnight UTC.

```csharp
public string? Sunset { get; init; }
```
