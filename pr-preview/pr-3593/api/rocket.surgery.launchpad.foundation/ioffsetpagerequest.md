# IOffsetPageRequest

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1473`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3593-merge.Sha.389bfd6749ab42da7beeed942d985478900b4dd6/src/Foundation/IOffsetPageRequest.cs)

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

- [Page](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation/ioffsetpagerequest/properties.md#page) : `int?` `abstract` `get` -- The number of the page to answer, from 1; null for the first page.
- [PageSize](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation/ioffsetpagerequest/properties.md#pagesize) : `int?` `abstract` `get` -- How many items a page holds; null for the handler's default.
