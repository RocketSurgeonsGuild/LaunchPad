# OffsetPages Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation.md)
- Type: [OffsetPages](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/offsetpages.md)
- Kind: `Methods`
- Members: `2`

How many pages an offset paged list has. A member of the page itself would travel with it, in JSON and as a GraphQL field, so the count is an extension of `Foundation.OffsetPage`1`, and [OffsetPages.Count(long, int)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/offsetpages/methods.md#count-long-int) takes the numbers of a page a client generated from an API document.

<a id="count"></a>
<a id="count-long-int"></a>

## Count(long, int)

- Name: `Count(long, int)`
- Modifiers: `static`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.a2b2887b72623cf1d6a00ee8bb4802d94245bfda/foundation/src/Foundation/Pages.cs#L118)

How many pages a list of `totalCount` items has, `pageSize` to a page; one when it is empty.

```csharp
public static class OffsetPages
{
    public static int Count(
        long totalCount,
        int pageSize)
    {
        // ...
    }
}
```

## Parameters

- `totalCount` (`long`)
  How many items the whole list has.
- `pageSize` (`int`)
  How many items a page holds; one page when it isn't positive.

## Returns

`int` -- The number of pages, from 1.

<a id="get-pagecount"></a>
<a id="get-pagecount-offsetpage-t"></a>

## get_PageCount(OffsetPage<T>)

- Name: `get_PageCount(OffsetPage<T>)`
- Modifiers: `static`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.a2b2887b72623cf1d6a00ee8bb4802d94245bfda/foundation/src/Foundation/Pages.cs#L123)

```csharp
public static class OffsetPages
{
    public static int get_PageCount<T>(
        OffsetPage<T> page)
    {
        // ...
    }
}
```

## Parameters

- `page` ([OffsetPage<T>](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/offsetpage-1.md))
