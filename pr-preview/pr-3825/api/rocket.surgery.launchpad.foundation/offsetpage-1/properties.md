# OffsetPage<T> Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation.md)
- Type: [OffsetPage<T>](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/offsetpage-1.md)
- Kind: `Properties`
- Members: `4`

One page of a list that is read by page number: the items, the page's number and size, and how many items the whole list has. The HTTP servers send a `Link` header with `first` and `last`, and `prev` and `next` where there is one.

<a id="items"></a>

## Items

- Name: `Items`
- Modifiers: `get; init`
- Returns: `IReadOnlyList<T>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/Foundation/Pages.cs)

The items of the page.

```csharp
public IReadOnlyList<T> Items { get; init; }
```

<a id="page"></a>

## Page

- Name: `Page`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/Foundation/Pages.cs)

The number of the page, from 1.

```csharp
public int Page { get; init; }
```

<a id="pagesize"></a>

## PageSize

- Name: `PageSize`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/Foundation/Pages.cs)

How many items a page holds.

```csharp
public int PageSize { get; init; }
```

<a id="totalcount"></a>

## TotalCount

- Name: `TotalCount`
- Modifiers: `get; init`
- Returns: `long`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/Foundation/Pages.cs)

How many items the whole list has.

```csharp
public long TotalCount { get; init; }
```
