# OffsetPageWindow Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.md)
- Type: [OffsetPageWindow](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md)
- Kind: `Properties`
- Members: `3`

What a list operation reads for a page: the page and its size, within the limits of the application, and how many items come before it.

<a id="page"></a>

## Page

- Name: `Page`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/foundation/src/Foundation/Pages.cs#L141)

The number of the page, from 1.

```csharp
public int Page { get; }
```

<a id="pagesize"></a>

## PageSize

- Name: `PageSize`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/foundation/src/Foundation/Pages.cs#L144)

How many items the page holds at most, from 1.

```csharp
public int PageSize { get; }
```

<a id="skip"></a>

## Skip

- Name: `Skip`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/foundation/src/Foundation/Pages.cs#L150)

How many items come before the page. It is `Int32.MaxValue` where they are more than an `Int32` counts, so a page number far behind the last page of a list that is no longer than that skips every item and doesn't start over.

```csharp
public int Skip { get; }
```
