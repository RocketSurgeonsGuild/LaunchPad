# OffsetPages

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3590/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1467`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3590-merge.Sha.f4cda1586e353bd4cab356da82461d65fe98a915/src/Foundation/Pages.cs)

How many pages an offset paged list has. A member of the page itself would travel with it, in JSON and as a GraphQL field, so the count is an extension of `Foundation.OffsetPage`1`, and [OffsetPages.Count(long, int)](/LaunchPad/pr-preview/pr-3590/api/rocket.surgery.launchpad.foundation/offsetpages/methods.md#count-long-int) takes the numbers of a page a client generated from an API document.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public static class OffsetPages
{
    // ...
}
```

## Methods

- [Count(long, int)](/LaunchPad/pr-preview/pr-3590/api/rocket.surgery.launchpad.foundation/offsetpages/methods.md#count-long-int) : `int` `static` -- How many pages a list of `totalCount` items has, `pageSize` to a page; one when it is empty.
- [get_PageCount(OffsetPage<T>)](/LaunchPad/pr-preview/pr-3590/api/rocket.surgery.launchpad.foundation/offsetpages/methods.md#get-pagecount-offsetpage-t) : `int` `static`
