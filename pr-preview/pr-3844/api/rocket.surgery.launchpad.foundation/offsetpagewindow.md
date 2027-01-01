# OffsetPageWindow

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1587`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/foundation/src/Foundation/Pages.cs)
- Implements: `IEquatable<OffsetPageWindow>`

What a list operation reads for a page: the page and its size, within the limits of the application, and how many items come before it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed record OffsetPageWindow
    : System.IEquatable<Rocket.Surgery.LaunchPad.Foundation.OffsetPageWindow>
{
    // ...
}
```

## Properties

- [Page](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/properties.md#page) : `int` `get` -- The number of the page, from 1.
- [PageSize](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/properties.md#pagesize) : `int` `get` -- How many items the page holds at most, from 1.
- [Skip](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/properties.md#skip) : `int` `get` -- How many items come before the page. It is `Int32.MaxValue` where they are more than an `Int32` counts, so a page number far behind the last page of a list that is no longer than that skips every item and doesn't start over.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/methods.md#clone) : [OffsetPageWindow](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(OffsetPageWindow?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/methods.md#equals-offsetpagewindow) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(OffsetPageWindow?, OffsetPageWindow?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/methods.md#op-equality-offsetpagewindow-offsetpagewindow) : `bool` `static`
- [op_Inequality(OffsetPageWindow?, OffsetPageWindow?)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/methods.md#op-inequality-offsetpagewindow-offsetpagewindow) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/offsetpagewindow/methods.md#tostring) : `string` -- Returns a string that represents the current object.

## See Also

- [PageRequests](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.foundation/pagerequests.md)
