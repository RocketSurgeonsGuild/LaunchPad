# IdempotencyCaller Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyCaller](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller.md)
- Kind: `Methods`
- Members: `7`

Whose idempotency key it is, as an [IIdempotencyScope](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/iidempotencyscope.md) answers it: a caller with a name of its own, nobody ( [IdempotencyCaller.Anonymous](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#anonymous)), or a caller that can't be told from another ( [IdempotencyCaller.Unknown](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#unknown)), whose request fails.

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object)

- Name: `Equals(object)`
- Modifiers: `override`
- Returns: `bool`

Indicates whether this instance and a specified object are equal.

```csharp
public struct IdempotencyCaller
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

<a id="equals-idempotencycaller"></a>

## Equals(IdempotencyCaller)

- Name: `Equals(IdempotencyCaller)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public struct IdempotencyCaller
{
    public bool Equals(
        IdempotencyCaller other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([IdempotencyCaller](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller.md))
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
public struct IdempotencyCaller
{
    public override int GetHashCode()
    {
        // ...
    }
}
```

## Returns

`int` -- A 32-bit signed integer that is the hash code for this instance.

<a id="named"></a>
<a id="named-string"></a>

## Named(string?)

- Name: `Named(string?)`
- Modifiers: `static`
- Returns: [IdempotencyCaller](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/foundation/src/Foundation/Idempotency/IdempotencyCaller.cs#L32)

A caller by what tells it from every other one: the ID of a user, of a tenant or of a client application.

```csharp
public struct IdempotencyCaller
{
    public static IdempotencyCaller Named(
        string? name)
    {
        // ...
    }
}
```

## Parameters

- `name` (`string?`)
  The name. Without one, null or blank, the caller is [IdempotencyCaller.Unknown](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#unknown), and so is one that isn't valid Unicode text, as stores write such names alike.

## Returns

[IdempotencyCaller](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller.md) -- The caller.

<a id="op-equality"></a>
<a id="op-equality-idempotencycaller-idempotencycaller"></a>

## op_Equality(IdempotencyCaller, IdempotencyCaller)

- Name: `op_Equality(IdempotencyCaller, IdempotencyCaller)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public struct IdempotencyCaller
{
    public static bool operator ==(
        IdempotencyCaller left,
        IdempotencyCaller right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([IdempotencyCaller](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller.md))
- `right` ([IdempotencyCaller](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller.md))

<a id="op-inequality"></a>
<a id="op-inequality-idempotencycaller-idempotencycaller"></a>

## op_Inequality(IdempotencyCaller, IdempotencyCaller)

- Name: `op_Inequality(IdempotencyCaller, IdempotencyCaller)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public struct IdempotencyCaller
{
    public static bool operator !=(
        IdempotencyCaller left,
        IdempotencyCaller right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([IdempotencyCaller](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller.md))
- `right` ([IdempotencyCaller](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/idempotencycaller.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/foundation/src/Foundation/Idempotency/IdempotencyCaller.cs#L36)

Returns the fully qualified type name of this instance.

```csharp
public struct IdempotencyCaller
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- The fully qualified type name.
