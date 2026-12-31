# OffsetPage<T> Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation.md)
- Type: [OffsetPage<T>](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/offsetpage-1.md)
- Kind: `Constructors`
- Members: `2`

One page of a list that is read by page number: the items, the page's number and size, and how many items the whole list has. The HTTP servers send a `Link` header with `first` and `last`, and `prev` and `next` where there is one.

<a id="constructor"></a>

## OffsetPage

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/foundation/src/Foundation/Pages.cs#L73-L94)

An empty first page.

```csharp
public record OffsetPage<T>
{
    public OffsetPage()
    {
        // ...
    }
}
```

<a id="constructor-ireadonlylist-t-int-int-long"></a>

## OffsetPage(IReadOnlyList<T>, int, int, long)

- Name: `Constructor(IReadOnlyList<T>, int, int, long)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/foundation/src/Foundation/Pages.cs#L80-L94)

A page of items.

```csharp
public record OffsetPage<T>
{
    public OffsetPage(
        IReadOnlyList<T> items,
        int page,
        int pageSize,
        long totalCount)
    {
        // ...
    }
}
```

## Parameters

- `items` (`IReadOnlyList<T>`)
  The items of the page.
- `page` (`int`)
  The number of the page, from 1.
- `pageSize` (`int`)
  How many items a page holds.
- `totalCount` (`long`)
  How many items the whole list has.
