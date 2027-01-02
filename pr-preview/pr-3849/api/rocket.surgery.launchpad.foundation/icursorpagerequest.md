# ICursorPageRequest

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/ICursorPageRequest.cs)

The members of a request that asks for one page of a cursor paged list: where the page starts and how many items it holds. The request declares them itself (as query string members of a GET), and its response is a `Foundation.CursorPage`1`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface ICursorPageRequest
{
    // ...
}
```

## Properties

- [After](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/icursorpagerequest/properties.md#after) : `string?` `abstract` `get` -- The cursor of the page to answer, the `CursorPage`1.Next` of the page before it; null for the first page.
- [Limit](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/icursorpagerequest/properties.md#limit) : `int?` `abstract` `get` -- How many items the page holds at most; null for the handler's default.
