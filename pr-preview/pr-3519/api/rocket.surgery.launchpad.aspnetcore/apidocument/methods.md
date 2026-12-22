# ApiDocument Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [ApiDocument](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.aspnetcore/apidocument.md)
- Kind: `Methods`
- Members: `8`

A document for the viewer of `Rocket.Surgery.LaunchPad.Scalar` to list after the application's OpenAPI documents, which it finds itself: an AsyncAPI document, for one.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [ApiDocument](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.aspnetcore/apidocument.md)

```csharp
public record ApiDocument
{
    public ApiDocument <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-string-string"></a>

## Deconstruct(string, string)

- Name: `Deconstruct(string, string)`

```csharp
public record ApiDocument
{
    public void Deconstruct(
        out string Title,
        out string Url)
    {
        // ...
    }
}
```

## Parameters

- `Title` (`string`)
- `Url` (`string`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record ApiDocument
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

<a id="equals-apidocument"></a>

## Equals(ApiDocument?)

- Name: `Equals(ApiDocument?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record ApiDocument
{
    public bool Equals(
        ApiDocument? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([ApiDocument?](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.aspnetcore/apidocument.md))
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
public record ApiDocument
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
<a id="op-equality-apidocument-apidocument"></a>

## op_Equality(ApiDocument?, ApiDocument?)

- Name: `op_Equality(ApiDocument?, ApiDocument?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ApiDocument
{
    public static bool operator ==(
        ApiDocument? left,
        ApiDocument? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ApiDocument?](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.aspnetcore/apidocument.md))
- `right` ([ApiDocument?](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.aspnetcore/apidocument.md))

<a id="op-inequality"></a>
<a id="op-inequality-apidocument-apidocument"></a>

## op_Inequality(ApiDocument?, ApiDocument?)

- Name: `op_Inequality(ApiDocument?, ApiDocument?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ApiDocument
{
    public static bool operator !=(
        ApiDocument? left,
        ApiDocument? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ApiDocument?](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.aspnetcore/apidocument.md))
- `right` ([ApiDocument?](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.aspnetcore/apidocument.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record ApiDocument
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
