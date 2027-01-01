# InboxContents Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [InboxContents](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md)
- Kind: `Methods`
- Members: `9`

What is in an inbox at one moment.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [InboxContents](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md)

```csharp
public record InboxContents
{
    public InboxContents <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-int-datetimeoffset"></a>

## Deconstruct(int, DateTimeOffset?)

- Name: `Deconstruct(int, DateTimeOffset?)`

```csharp
public record InboxContents
{
    public void Deconstruct(
        out int Remembered,
        out DateTimeOffset? Oldest)
    {
        // ...
    }
}
```

## Parameters

- `Remembered` (`int`)
- `Oldest` (`DateTimeOffset?`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record InboxContents
{
    public override bool Equals(
        object? obj)
    {
        // ...
    }
}
```

## Parameters

- `obj` (`object?`)
  The object to compare with the current object.

## Returns

`bool` -- `true` if the specified object is equal to the current object; otherwise, `false`.

<a id="equals-inboxcontents"></a>

## Equals(InboxContents?)

- Name: `Equals(InboxContents?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record InboxContents
{
    public bool Equals(
        InboxContents? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([InboxContents?](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md))
  An object to compare with this object.

## Returns

`bool` -- `true` if the current object is equal to the `other` parameter; otherwise, `false`.

<a id="gethashcode"></a>

## GetHashCode

- Name: `GetHashCode`
- Modifiers: `override`
- Returns: `int`

Serves as the default hash function.

```csharp
public record InboxContents
{
    public override int GetHashCode()
    {
        // ...
    }
}
```

## Returns

`int` -- A hash code for the current object.

<a id="oldestage"></a>
<a id="oldestage-datetimeoffset"></a>

## OldestAge(DateTimeOffset)

- Name: `OldestAge(DateTimeOffset)`
- Modifiers: `nullable`
- Returns: `TimeSpan?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/eventing/src/Events.Consumers/InboxContents.cs#L17-L19)

How long ago the event was handled that is remembered the longest, or null when there is none.

```csharp
public record InboxContents
{
    public TimeSpan? OldestAge(
        DateTimeOffset now)
    {
        // ...
    }
}
```

## Parameters

- `now` (`DateTimeOffset`)
  The time now.

## Returns

`TimeSpan?` -- The time since it was handled. It is never negative, although the clocks of two instances can disagree.

<a id="op-equality"></a>
<a id="op-equality-inboxcontents-inboxcontents"></a>

## op_Equality(InboxContents?, InboxContents?)

- Name: `op_Equality(InboxContents?, InboxContents?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record InboxContents
{
    public static bool operator ==(
        InboxContents? left,
        InboxContents? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([InboxContents?](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md))
- `right` ([InboxContents?](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md))

<a id="op-inequality"></a>
<a id="op-inequality-inboxcontents-inboxcontents"></a>

## op_Inequality(InboxContents?, InboxContents?)

- Name: `op_Inequality(InboxContents?, InboxContents?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record InboxContents
{
    public static bool operator !=(
        InboxContents? left,
        InboxContents? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([InboxContents?](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md))
- `right` ([InboxContents?](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers/inboxcontents.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record InboxContents
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
