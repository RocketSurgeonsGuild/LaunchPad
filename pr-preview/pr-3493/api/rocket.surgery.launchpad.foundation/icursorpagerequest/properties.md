# ICursorPageRequest Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3493/api/rocket.surgery.launchpad.foundation.md)
- Type: [ICursorPageRequest](/LaunchPad/pr-preview/pr-3493/api/rocket.surgery.launchpad.foundation/icursorpagerequest.md)
- Kind: `Properties`
- Members: `2`

The members of a request that asks for one page of a cursor paged list: where the page starts and how many items it holds. The request declares them itself (as query string members of a GET), and its response is a `Foundation.CursorPage`1`.

<a id="after"></a>

## After

- Name: `After`
- Modifiers: `abstract` `nullable` `get`
- Returns: `string?`

The cursor of the page to answer, the `CursorPage`1.Next` of the page before it; null for the first page.

```csharp
public abstract string? After { get; }
```

<a id="limit"></a>

## Limit

- Name: `Limit`
- Modifiers: `abstract` `nullable` `get`
- Returns: `int?`

How many items the page holds at most; null for the handler's default.

```csharp
public abstract int? Limit { get; }
```
