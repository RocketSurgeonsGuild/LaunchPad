# CursorPage<T>

- Kind: `record`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1928`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/foundation/src/Foundation/Pages.cs)
- Implements: `IEquatable<CursorPage<T>>`

One page of a list that is read with a cursor: the items, and the cursor of the next page. The HTTP servers send a `Link` header with `rel="next"` when there is a next page.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed record CursorPage<T>
    : System.IEquatable<Rocket.Surgery.LaunchPad.Foundation.CursorPage<T>>
{
    // ...
}
```

## Type Parameters

- `T` -- The type of the items.

## Constructors

- [CursorPage](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/constructors.md#constructor) -- An empty last page.
- [CursorPage(IReadOnlyList<T>, string?)](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/constructors.md#constructor-ireadonlylist-t-string) -- A page of items, and the cursor of the page after it.

## Properties

- [Items](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/properties.md#items) : `IReadOnlyList<T>` `get; init` -- The items of the page.
- [Next](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/properties.md#next) : `string?` `get; init` -- The cursor of the next page, which a request sends as its [ICursorPageRequest.After](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/icursorpagerequest/properties.md#after); null on the last page.

## Methods

- [<Clone>$](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/methods.md#clone) : [CursorPage<T>](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1.md)
- [Equals(object?)](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/methods.md#equals-object) : `bool` -- Determines whether the specified object is equal to the current object.
- [Equals(CursorPage<T>)](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/methods.md#equals-cursorpage-t) : `bool` -- Indicates whether the current object is equal to another object of the same type.
- [GetHashCode](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/methods.md#gethashcode) : `int` -- Serves as the default hash function.
- [op_Equality(CursorPage<T>, CursorPage<T>)](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/methods.md#op-equality-cursorpage-t-cursorpage-t) : `bool` `static`
- [op_Inequality(CursorPage<T>, CursorPage<T>)](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/methods.md#op-inequality-cursorpage-t-cursorpage-t) : `bool` `static`
- [ToString](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/cursorpage-1/methods.md#tostring) : `string` -- Returns a string that represents the current object.
