# OffsetPages

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.586`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.e2e0f13b69b4c9d0b2a5aa2d6760e329790b2c91/src/Foundation/Pages.cs)

How many pages an offset paged list has. A member of the page itself would travel with it, in JSON and as a GraphQL field, so the count is an extension of `Foundation.OffsetPage`1`, and [OffsetPages.Count(long, int)](/LaunchPad/api/rocket.surgery.launchpad.foundation/offsetpages/methods.md#count-long-int) takes the numbers of a page a client generated from an API document.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public static class OffsetPages
{
    // ...
}
```

## Methods

- [Count(long, int)](/LaunchPad/api/rocket.surgery.launchpad.foundation/offsetpages/methods.md#count-long-int) : `int` `static` -- How many pages a list of `totalCount` items has, `pageSize` to a page; one when it is empty.
- [get_PageCount(OffsetPage<T>)](/LaunchPad/api/rocket.surgery.launchpad.foundation/offsetpages/methods.md#get-pagecount-offsetpage-t) : `int` `static`
