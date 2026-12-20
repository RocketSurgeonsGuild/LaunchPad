# NoContent Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation.md)
- Type: [NoContent](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation/nocontent.md)
- Kind: `Methods`
- Members: `6`

The value case of a union response that answers with nothing: `union DeleteRocketResult(NoContent, NotFound)`. HTTP 204, gRPC `Empty`, GraphQL `true`.

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object)

- Name: `Equals(object)`
- Modifiers: `override`
- Returns: `bool`

Indicates whether this instance and a specified object are equal.

```csharp
public struct NoContent
{
    public override bool Equals(
        object obj)
    {
        // ...
    }
}
```

## Parameters

- `obj` (`object`)
  The object to compare with the current instance.

## Returns

`bool` -- `true` if `obj` and this instance are the same type and represent the same value; otherwise, `false`.

<a id="equals-nocontent"></a>

## Equals(NoContent)

- Name: `Equals(NoContent)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public struct NoContent
{
    public bool Equals(
        NoContent other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([NoContent](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation/nocontent.md))
  An object to compare with this object.

## Returns

`bool` -- `true` if the current object is equal to the `other` parameter; otherwise, `false`.

<a id="gethashcode"></a>

## GetHashCode

- Name: `GetHashCode`
- Modifiers: `override`
- Returns: `int`

Returns the hash code for this instance.

```csharp
public struct NoContent
{
    public override int GetHashCode()
    {
        // ...
    }
}
```

## Returns

`int` -- A 32-bit signed integer that is the hash code for this instance.

<a id="op-equality"></a>
<a id="op-equality-nocontent-nocontent"></a>

## op_Equality(NoContent, NoContent)

- Name: `op_Equality(NoContent, NoContent)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public struct NoContent
{
    public static bool operator ==(
        NoContent left,
        NoContent right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([NoContent](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation/nocontent.md))
- `right` ([NoContent](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation/nocontent.md))

<a id="op-inequality"></a>
<a id="op-inequality-nocontent-nocontent"></a>

## op_Inequality(NoContent, NoContent)

- Name: `op_Inequality(NoContent, NoContent)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public struct NoContent
{
    public static bool operator !=(
        NoContent left,
        NoContent right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([NoContent](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation/nocontent.md))
- `right` ([NoContent](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation/nocontent.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns the fully qualified type name of this instance.

```csharp
public struct NoContent
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- The fully qualified type name.
