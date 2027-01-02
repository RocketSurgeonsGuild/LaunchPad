# IOffsetPageRequest

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.754`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/foundation/src/Foundation/IOffsetPageRequest.cs)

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

- [Page](/LaunchPad/api/rocket.surgery.launchpad.foundation/ioffsetpagerequest/properties.md#page) : `int?` `abstract` `get` -- The number of the page to answer, from 1; null for the first page.
- [PageSize](/LaunchPad/api/rocket.surgery.launchpad.foundation/ioffsetpagerequest/properties.md#pagesize) : `int?` `abstract` `get` -- How many items a page holds; null for the handler's default.
