# CursorPage<T> Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation.md)
- Type: [CursorPage<T>](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/cursorpage-1.md)
- Kind: `Properties`
- Members: `2`

One page of a list that is read with a cursor: the items, and the cursor of the next page. The HTTP servers send a `Link` header with `rel="next"` when there is a next page.

<a id="items"></a>

## Items

- Name: `Items`
- Modifiers: `get; init`
- Returns: `IReadOnlyList<T>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/foundation/src/Foundation/Pages.cs)

The items of the page.

```csharp
public IReadOnlyList<T> Items { get; init; }
```

<a id="next"></a>

## Next

- Name: `Next`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/foundation/src/Foundation/Pages.cs)

The cursor of the next page, which a request sends as its [ICursorPageRequest.After](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/icursorpagerequest/properties.md#after); null on the last page.

```csharp
public string? Next { get; init; }
```
