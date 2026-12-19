# PrimitiveCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Primitives](/LaunchPad/pr-preview/pr-3486/api/rocket.surgery.launchpad.primitives.md)
- Type: [PrimitiveCollectionExtensions](/LaunchPad/pr-preview/pr-3486/api/rocket.surgery.launchpad.primitives/primitivecollectionextensions.md)
- Kind: `Methods`
- Members: `3`

Creates domain primitives from collections of values.

<a id="todomainprimitivearray"></a>
<a id="todomainprimitivearray-ienumerable-tvalue"></a>

## ToDomainPrimitiveArray(IEnumerable<TValue>)

- Name: `ToDomainPrimitiveArray(IEnumerable<TValue>)`
- Modifiers: `extension`
- Returns: `TPrimitive[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3486-merge.Sha.43e646346f1c9d0539774f6772d3f39264663130/src/Primitives/PrimitiveCollectionExtensions.cs)

Creates a domain primitive from every value, or throws for the first value its rules reject, naming its index.

```csharp
public static class PrimitiveCollectionExtensions
{
    public static TPrimitive[] ToDomainPrimitiveArray<TPrimitive, TValue>(
        this IEnumerable<TValue> values)
    {
        // ...
    }
}
```

## Parameters

- `values` (`IEnumerable<TValue>`)
  The values.

## Returns

`TPrimitive[]` -- The domain primitives.

<a id="todomainprimitivearray-readonlyspan-tvalue"></a>

## ToDomainPrimitiveArray(ReadOnlySpan<TValue>)

- Name: `ToDomainPrimitiveArray(ReadOnlySpan<TValue>)`
- Modifiers: `extension`
- Returns: `TPrimitive[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3486-merge.Sha.43e646346f1c9d0539774f6772d3f39264663130/src/Primitives/PrimitiveCollectionExtensions.cs)

Creates a domain primitive from every value, or throws for the first value its rules reject, naming its index.

```csharp
public static class PrimitiveCollectionExtensions
{
    public static TPrimitive[] ToDomainPrimitiveArray<TPrimitive, TValue>(
        this ReadOnlySpan<TValue> values)
    {
        // ...
    }
}
```

## Parameters

- `values` (`ReadOnlySpan<TValue>`)
  The values.

## Returns

`TPrimitive[]` -- The domain primitives.

<a id="todomainprimitivelist"></a>
<a id="todomainprimitivelist-ienumerable-tvalue"></a>

## ToDomainPrimitiveList(IEnumerable<TValue>)

- Name: `ToDomainPrimitiveList(IEnumerable<TValue>)`
- Modifiers: `extension`
- Returns: `List<TPrimitive>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3486-merge.Sha.43e646346f1c9d0539774f6772d3f39264663130/src/Primitives/PrimitiveCollectionExtensions.cs#L20-L28)

Creates a domain primitive from every value, or throws for the first value its rules reject, naming its index.

```csharp
public static class PrimitiveCollectionExtensions
{
    public static List<TPrimitive> ToDomainPrimitiveList<TPrimitive, TValue>(
        this IEnumerable<TValue> values)
    {
        // ...
    }
}
```

## Parameters

- `values` (`IEnumerable<TValue>`)
  The values.

## Returns

`List<TPrimitive>` -- The domain primitives.
