# PageRequests Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation.md)
- Type: [PageRequests](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/pagerequests.md)
- Kind: `Methods`
- Members: `2`

Turns what a request for a page asks for into a page a list operation can read: the first page and the default size where it doesn't say, and the nearest value within the limits where it asks for one outside them. Foundation sets no limit of its own, and refuses nothing: a validation rule on the request's members does, and has run by then.

<a id="limitwithin"></a>
<a id="limitwithin-icursorpagerequest-int-int"></a>

## LimitWithin(ICursorPageRequest, int, int)

- Name: `LimitWithin(ICursorPageRequest, int, int)`
- Modifiers: `extension`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Pages.cs#L187-L190)

How many items to read for `request`.

```csharp
public static class PageRequests
{
    public static int LimitWithin(
        this ICursorPageRequest request,
        int defaultLimit,
        int maxLimit)
    {
        // ...
    }
}
```

## Parameters

- `request` ([ICursorPageRequest](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/icursorpagerequest.md))
  The request for a page.
- `defaultLimit` (`int`)
  How many items a page holds when the request doesn't say.
- `maxLimit` (`int`)
  How many items a page holds at most.

## Returns

`int` -- The number of items, from 1 to `maxLimit`.

## Exceptions

- `ArgumentOutOfRangeException` -- `defaultLimit` is less than 1, or more than `maxLimit`.

<a id="within"></a>
<a id="within-ioffsetpagerequest-int-int"></a>

## Within(IOffsetPageRequest, int, int)

- Name: `Within(IOffsetPageRequest, int, int)`
- Modifiers: `extension`
- Returns: [OffsetPageWindow](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Pages.cs#L171-L174)

The page and page size to read for `request`.

```csharp
public static class PageRequests
{
    public static OffsetPageWindow Within(
        this IOffsetPageRequest request,
        int defaultPageSize,
        int maxPageSize)
    {
        // ...
    }
}
```

## Parameters

- `request` ([IOffsetPageRequest](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/ioffsetpagerequest.md))
  The request for a page.
- `defaultPageSize` (`int`)
  How many items a page holds when the request doesn't say.
- `maxPageSize` (`int`)
  How many items a page holds at most.

## Returns

[OffsetPageWindow](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md) -- The page, which is never before the first, and its size, from 1 to `maxPageSize`.

## Exceptions

- `ArgumentOutOfRangeException` -- `defaultPageSize` is less than 1, or more than `maxPageSize`.
