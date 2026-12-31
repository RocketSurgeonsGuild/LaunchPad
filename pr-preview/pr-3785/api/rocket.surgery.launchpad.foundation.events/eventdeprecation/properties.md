# EventDeprecation Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventDeprecation](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.events/eventdeprecation.md)
- Kind: `Properties`
- Members: `4`

Says that an event is deprecated: its type is `[Obsolete]`, and may have a `Foundation.DeprecatedAttribute` with its dates.

<a id="date"></a>

## Date

- Name: `Date`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.423f6782f86523a0243f0f4410881d937240d9e9/eventing/src/Foundation.Events/EventDeprecation.cs)

The day the event is deprecated from, `yyyy-MM-dd`, at midnight UTC.

```csharp
public string? Date { get; init; }
```

<a id="link"></a>

## Link

- Name: `Link`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.423f6782f86523a0243f0f4410881d937240d9e9/eventing/src/Foundation.Events/EventDeprecation.cs)

Where a reader learns about the deprecation and what replaces the event.

```csharp
public string? Link { get; init; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.423f6782f86523a0243f0f4410881d937240d9e9/eventing/src/Foundation.Events/EventDeprecation.cs)

The message of the `[Obsolete]`.

```csharp
public string? Message { get; init; }
```

<a id="sunset"></a>

## Sunset

- Name: `Sunset`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3785-merge.Sha.423f6782f86523a0243f0f4410881d937240d9e9/eventing/src/Foundation.Events/EventDeprecation.cs)

The day the event is no longer sent, `yyyy-MM-dd`, at midnight UTC.

```csharp
public string? Sunset { get; init; }
```
