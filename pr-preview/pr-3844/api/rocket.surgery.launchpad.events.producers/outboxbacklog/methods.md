# OutboxBacklog Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxBacklog](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)
- Kind: `Methods`
- Members: `9`

What is in an outbox at one moment.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [OutboxBacklog](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)

```csharp
public record OutboxBacklog
{
    public OutboxBacklog <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-int-datetimeoffset-int"></a>

## Deconstruct(int, DateTimeOffset?, int)

- Name: `Deconstruct(int, DateTimeOffset?, int)`

```csharp
public record OutboxBacklog
{
    public void Deconstruct(
        out int Waiting,
        out DateTimeOffset? Oldest,
        out int Refused)
    {
        // ...
    }
}
```

## Parameters

- `Waiting` (`int`)
- `Oldest` (`DateTimeOffset?`)
- `Refused` (`int`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record OutboxBacklog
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

<a id="equals-outboxbacklog"></a>

## Equals(OutboxBacklog?)

- Name: `Equals(OutboxBacklog?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record OutboxBacklog
{
    public bool Equals(
        OutboxBacklog? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([OutboxBacklog?](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md))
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
public record OutboxBacklog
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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Producers/OutboxBacklog.cs#L18-L20)

How long the event that is first in line has waited, or null when none waits.

```csharp
public record OutboxBacklog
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

`TimeSpan?` -- The time since it was published. It is never negative, although the clocks of two instances can disagree.

<a id="op-equality"></a>
<a id="op-equality-outboxbacklog-outboxbacklog"></a>

## op_Equality(OutboxBacklog?, OutboxBacklog?)

- Name: `op_Equality(OutboxBacklog?, OutboxBacklog?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record OutboxBacklog
{
    public static bool operator ==(
        OutboxBacklog? left,
        OutboxBacklog? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OutboxBacklog?](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md))
- `right` ([OutboxBacklog?](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md))

<a id="op-inequality"></a>
<a id="op-inequality-outboxbacklog-outboxbacklog"></a>

## op_Inequality(OutboxBacklog?, OutboxBacklog?)

- Name: `op_Inequality(OutboxBacklog?, OutboxBacklog?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record OutboxBacklog
{
    public static bool operator !=(
        OutboxBacklog? left,
        OutboxBacklog? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OutboxBacklog?](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md))
- `right` ([OutboxBacklog?](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record OutboxBacklog
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
