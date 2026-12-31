# CursorPage<T> Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.foundation.md)
- Type: [CursorPage<T>](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.foundation/cursorpage-1.md)
- Kind: `Constructors`
- Members: `2`

One page of a list that is read with a cursor: the items, and the cursor of the next page. The HTTP servers send a `Link` header with `rel="next"` when there is a next page.

<a id="constructor"></a>

## CursorPage

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3828-merge.Sha.0a3b373f2d96677d2345448485586ef7e60068b3/foundation/src/Foundation/Pages.cs#L43-L56)

An empty last page.

```csharp
public record CursorPage<T>
{
    public CursorPage()
    {
        // ...
    }
}
```

<a id="constructor-ireadonlylist-t-string"></a>

## CursorPage(IReadOnlyList<T>, string?)

- Name: `Constructor(IReadOnlyList<T>, string?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3828-merge.Sha.0a3b373f2d96677d2345448485586ef7e60068b3/foundation/src/Foundation/Pages.cs#L48-L56)

A page of items, and the cursor of the page after it.

```csharp
public record CursorPage<T>
{
    public CursorPage(
        IReadOnlyList<T> items,
        string? next)
    {
        // ...
    }
}
```

## Parameters

- `items` (`IReadOnlyList<T>`)
  The items of the page.
- `next` (`string?`)
  The cursor of the next page; null on the last page.
