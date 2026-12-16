# IOffsetPageRequest Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3469/api/rocket.surgery.launchpad.foundation.md)
- Type: [IOffsetPageRequest](/LaunchPad/pr-preview/pr-3469/api/rocket.surgery.launchpad.foundation/ioffsetpagerequest.md)
- Kind: `Properties`
- Members: `2`

The members of a request that asks for one page of an offset paged list: the page number, from 1, and how many items a page holds. The request declares them itself (as query string members of a GET), and its response is an `Foundation.OffsetPage`1`.

<a id="page"></a>

## Page

- Name: `Page`
- Modifiers: `abstract` `nullable` `get`
- Returns: `int?`

The number of the page to answer, from 1; null for the first page.

```csharp
public abstract int? Page { get; }
```

<a id="pagesize"></a>

## PageSize

- Name: `PageSize`
- Modifiers: `abstract` `nullable` `get`
- Returns: `int?`

How many items a page holds; null for the handler's default.

```csharp
public abstract int? PageSize { get; }
```
