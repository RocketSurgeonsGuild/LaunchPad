# OffsetPage<T>

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1743`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3725-merge.Sha.7d439f35d1e8e492acbd7a6226b8143fc1418c43/foundation/src/Foundation/Pages.cs)
- Implements: `IEquatable<OffsetPage<T>>`

One page of a list that is read by page number: the items, the page's number and size, and how many items the whole list has. The HTTP servers send a `Link` header with `first` and `last`, and `prev` and `next` where there is one.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed record OffsetPage<T>
    : System.IEquatable<Rocket.Surgery.LaunchPad.Foundation.OffsetPage<T>>
{
    // ...
}
```

## Type Parameters

- `T` -- The type of the items.

## Constructors

- [OffsetPage](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/constructors.md#constructor) -- An empty first page.
- [OffsetPage(IReadOnlyList<T>, int, int, long)](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/constructors.md#constructor-ireadonlylist-t-int-int-long) -- A page of items.

## Properties

- [Items](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/properties.md#items) : `IReadOnlyList<T>` `get; init` -- The items of the page.
- [Page](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/properties.md#page) : `int` `get; init` -- The number of the page, from 1.
- [PageSize](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/properties.md#pagesize) : `int` `get; init` -- How many items a page holds.
- [TotalCount](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/properties.md#totalcount) : `long` `get; init` -- How many items the whole list has.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/methods.md#clone) : [OffsetPage<T>](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1.md)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(OffsetPage<T>)](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/methods.md#equals-offsetpage-t) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(OffsetPage<T>, OffsetPage<T>)](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/methods.md#op-equality-offsetpage-t-offsetpage-t) : `bool` `static`
- [op_Inequality(OffsetPage<T>, OffsetPage<T>)](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/methods.md#op-inequality-offsetpage-t-offsetpage-t) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3725/api/rocket.surgery.launchpad.foundation/offsetpage-1/methods.md#tostring) : `string` -- Returns a string that represents the current object.
