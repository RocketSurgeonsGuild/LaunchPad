# ValidationResult Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationResult](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationresult.md)
- Kind: `Methods`
- Members: `8`

What validating a value found: every rule it did not meet. A result with no [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md) is valid, whatever warnings and information it carries.

<a id="equals"></a>
<a id="equals-validationresult"></a>

## Equals(ValidationResult)

- Name: `Equals(ValidationResult)`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3717-merge.Sha.1a52320a633459c85d763410af38e75e554ec824/foundation/src/Foundation/Validation/ValidationResult.cs#L81)

Indicates whether the current object is equal to another object of the same type.

```csharp
public struct ValidationResult
{
    public bool Equals(
        ValidationResult other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([ValidationResult](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationresult.md))
  An object to compare with this object.

## Returns

`bool` -- `true` if the current object is equal to the `other` parameter; otherwise, `false`.

<a id="equals-object"></a>

## Equals(object)

- Name: `Equals(object)`
- Modifiers: `override`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3717-merge.Sha.1a52320a633459c85d763410af38e75e554ec824/foundation/src/Foundation/Validation/ValidationResult.cs#L81)

Indicates whether this instance and a specified object are equal.

```csharp
public struct ValidationResult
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

<a id="gethashcode"></a>

## GetHashCode

- Name: `GetHashCode`
- Modifiers: `override`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3717-merge.Sha.1a52320a633459c85d763410af38e75e554ec824/foundation/src/Foundation/Validation/ValidationResult.cs#L86-L92)

Returns the hash code for this instance.

```csharp
public struct ValidationResult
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
<a id="op-equality-validationresult-validationresult"></a>

## op_Equality(ValidationResult, ValidationResult)

- Name: `op_Equality(ValidationResult, ValidationResult)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public struct ValidationResult
{
    public static bool operator ==(
        ValidationResult left,
        ValidationResult right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidationResult](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationresult.md))
- `right` ([ValidationResult](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationresult.md))

<a id="op-inequality"></a>
<a id="op-inequality-validationresult-validationresult"></a>

## op_Inequality(ValidationResult, ValidationResult)

- Name: `op_Inequality(ValidationResult, ValidationResult)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public struct ValidationResult
{
    public static bool operator !=(
        ValidationResult left,
        ValidationResult right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidationResult](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationresult.md))
- `right` ([ValidationResult](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationresult.md))

<a id="throwifinvalid"></a>

## ThrowIfInvalid

- Name: `ThrowIfInvalid`
- Returns: [ValidationResult](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationresult.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3717-merge.Sha.1a52320a633459c85d763410af38e75e554ec824/foundation/src/Foundation/Validation/ValidationResult.cs#L61)

Throws when the value was not valid.

```csharp
public struct ValidationResult
{
    public ValidationResult ThrowIfInvalid()
    {
        // ...
    }
}
```

## Returns

[ValidationResult](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationresult.md) -- This result, which may still hold warnings and information.

## Exceptions

- [ValidationFailedException](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/validationfailedexception.md) -- The result has an error.

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns the fully qualified type name of this instance.

```csharp
public struct ValidationResult
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- The fully qualified type name.

<a id="tounprocessableentity"></a>

## ToUnprocessableEntity

- Name: `ToUnprocessableEntity`
- Returns: [UnprocessableEntity](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/unprocessableentity.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3717-merge.Sha.1a52320a633459c85d763410af38e75e554ec824/foundation/src/Foundation/Validation/ValidationResult.cs#L74-L78)

The error case a request that was not valid is answered with: the errors, by the path of their member and in the order the rules ran. Warnings and information are not in it.

```csharp
public struct ValidationResult
{
    public UnprocessableEntity ToUnprocessableEntity()
    {
        // ...
    }
}
```

## Returns

[UnprocessableEntity](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.foundation/unprocessableentity.md) -- The error case.
