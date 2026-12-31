# ValidatedRule Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedRule](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Kind: `Methods`
- Members: `11`

One rule of a member.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [ValidatedRule](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedrule.md)

```csharp
public record ValidatedRule
{
    public ValidatedRule <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-string-ireadonlylist-string-bool-bool"></a>

## Deconstruct(string, IReadOnlyList<string>, bool, bool)

- Name: `Deconstruct(string, IReadOnlyList<string>, bool, bool)`

```csharp
public record ValidatedRule
{
    public void Deconstruct(
        out string Name,
        out IReadOnlyList<string> Arguments,
        out bool ForEachItem,
        out bool IsConditional)
    {
        // ...
    }
}
```

## Parameters

- `Name` (`string`)
- `Arguments` (`IReadOnlyList<string>`)
- `ForEachItem` (`bool`)
- `IsConditional` (`bool`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record ValidatedRule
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

<a id="equals-validatedrule"></a>

## Equals(ValidatedRule?)

- Name: `Equals(ValidatedRule?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record ValidatedRule
{
    public bool Equals(
        ValidatedRule? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([ValidatedRule?](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedrule.md))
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
public record ValidatedRule
{
    public override int GetHashCode()
    {
        // ...
    }
}
```

## Returns

`int` -- A hash code for the current object.

<a id="op-equality"></a>
<a id="op-equality-validatedrule-validatedrule"></a>

## op_Equality(ValidatedRule?, ValidatedRule?)

- Name: `op_Equality(ValidatedRule?, ValidatedRule?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ValidatedRule
{
    public static bool operator ==(
        ValidatedRule? left,
        ValidatedRule? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidatedRule?](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedrule.md))
- `right` ([ValidatedRule?](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedrule.md))

<a id="op-inequality"></a>
<a id="op-inequality-validatedrule-validatedrule"></a>

## op_Inequality(ValidatedRule?, ValidatedRule?)

- Name: `op_Inequality(ValidatedRule?, ValidatedRule?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ValidatedRule
{
    public static bool operator !=(
        ValidatedRule? left,
        ValidatedRule? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidatedRule?](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedrule.md))
- `right` ([ValidatedRule?](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedrule.md))

<a id="parse"></a>
<a id="parse-string"></a>

## Parse(string)

- Name: `Parse(string)`
- Modifiers: `static`
- Returns: [ValidatedRule](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3806-merge.Sha.181f99985af6ed6790984798182fc3a4d8262c47/foundation/src/Foundation/Validation/ValidationManifest.cs#L65-L127)

Reads a rule as the manifest states it.

```csharp
public record ValidatedRule
{
    public static ValidatedRule Parse(
        string text)
    {
        // ...
    }
}
```

## Parameters

- `text` (`string`)
  The rule: `each MaxLength(30)`.

## Returns

[ValidatedRule](/LaunchPad/pr-preview/pr-3806/api/rocket.surgery.launchpad.foundation/validatedrule.md) -- The rule.

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record ValidatedRule
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.

<a id="trygetnumber"></a>
<a id="trygetnumber-int-double"></a>

## TryGetNumber(int, double)

- Name: `TryGetNumber(int, double)`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3806-merge.Sha.181f99985af6ed6790984798182fc3a4d8262c47/foundation/src/Foundation/Validation/ValidationManifest.cs#L138-L140)

Reads an argument that is a number.

```csharp
public record ValidatedRule
{
    public bool TryGetNumber(
        int index,
        out double value)
    {
        // ...
    }
}
```

## Parameters

- `index` (`int`)
  Which argument.
- `value` (`double`)
  The number.

## Returns

`bool` -- Whether the argument is a number: one that names another member, or is an expression, is not.

<a id="trygettext"></a>
<a id="trygettext-int-string"></a>

## TryGetText(int, string)

- Name: `TryGetText(int, string)`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3806-merge.Sha.181f99985af6ed6790984798182fc3a4d8262c47/foundation/src/Foundation/Validation/ValidationManifest.cs#L151-L200)

Reads an argument that is text in quotes.

```csharp
public record ValidatedRule
{
    public bool TryGetText(
        int index,
        out string value)
    {
        // ...
    }
}
```

## Parameters

- `index` (`int`)
  Which argument.
- `value` (`string`)
  The text, without its quotes and escapes.

## Returns

`bool` -- Whether the argument is text in quotes.
