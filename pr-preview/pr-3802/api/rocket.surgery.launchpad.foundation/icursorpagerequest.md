# ICursorPageRequest

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1521`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3802-merge.Sha.f192051d59085877bfd3f2a467cb6b10fd02b0a1/foundation/src/Foundation/ICursorPageRequest.cs)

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

- [After](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation/icursorpagerequest/properties.md#after) : `string?` `abstract` `get` -- The cursor of the page to answer, the `CursorPage`1.Next` of the page before it; null for the first page.
- [Limit](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation/icursorpagerequest/properties.md#limit) : `int?` `abstract` `get` -- How many items the page holds at most; null for the handler's default.
