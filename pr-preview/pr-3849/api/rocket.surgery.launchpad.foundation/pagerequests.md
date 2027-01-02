# PageRequests

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Pages.cs)

Turns what a request for a page asks for into a page a list operation can read: the first page and the default size where it doesn't say, and the nearest value within the limits where it asks for one outside them. Foundation sets no limit of its own, and refuses nothing: a validation rule on the request's members does, and has run by then.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public static class PageRequests
{
    // ...
}
```

## Methods

- [LimitWithin(ICursorPageRequest, int, int)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/pagerequests/methods.md#limitwithin-icursorpagerequest-int-int) : `int` `extension` -- How many items to read for `request`.
- [Within(IOffsetPageRequest, int, int)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/pagerequests/methods.md#within-ioffsetpagerequest-int-int) : [OffsetPageWindow](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md) `extension` -- The page and page size to read for `request`.
