# EventDeprecation Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventDeprecation](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.foundation/eventdeprecation.md)
- Kind: `Properties`
- Members: `4`

Says that an event is deprecated: its type is `[Obsolete]`, and may have a [DeprecatedAttribute](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.foundation/deprecatedattribute.md) with its dates.

<a id="date"></a>

## Date

- Name: `Date`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3555-merge.Sha.83cbb9f72095e33fe232d89dd36db672dbd16ab2/src/Foundation/Events/EventDeprecation.cs)

The day the event is deprecated from, `yyyy-MM-dd`, at midnight UTC.

```csharp
public string? Date { get; init; }
```

<a id="link"></a>

## Link

- Name: `Link`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3555-merge.Sha.83cbb9f72095e33fe232d89dd36db672dbd16ab2/src/Foundation/Events/EventDeprecation.cs)

Where a reader learns about the deprecation and what replaces the event.

```csharp
public string? Link { get; init; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3555-merge.Sha.83cbb9f72095e33fe232d89dd36db672dbd16ab2/src/Foundation/Events/EventDeprecation.cs)

The message of the `[Obsolete]`.

```csharp
public string? Message { get; init; }
```

<a id="sunset"></a>

## Sunset

- Name: `Sunset`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3555-merge.Sha.83cbb9f72095e33fe232d89dd36db672dbd16ab2/src/Foundation/Events/EventDeprecation.cs)

The day the event is no longer sent, `yyyy-MM-dd`, at midnight UTC.

```csharp
public string? Sunset { get; init; }
```
