# IOffsetPageRequest

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1686`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.9628c6da2ac4002948f101fed0b3d70a31419f37/foundation/src/Foundation/IOffsetPageRequest.cs)

The members of a request that asks for one page of an offset paged list: the page number, from 1, and how many items a page holds. The request declares them itself (as query string members of a GET), and its response is an `Foundation.OffsetPage`1`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface IOffsetPageRequest
{
    // ...
}
```

## Properties

- [Page](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/ioffsetpagerequest/properties.md#page) : `int?` `abstract` `get` -- The number of the page to answer, from 1; null for the first page.
- [PageSize](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/ioffsetpagerequest/properties.md#pagesize) : `int?` `abstract` `get` -- How many items a page holds; null for the handler's default.
