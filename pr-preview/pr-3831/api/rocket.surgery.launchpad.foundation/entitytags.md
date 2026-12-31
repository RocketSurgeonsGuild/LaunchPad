# EntityTags

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1560`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3831-merge.Sha.b0a6fd66c8e9fdf4baec23597d62b9fcbbc18ae5/foundation/src/Foundation/EntityTags.cs)

Asks whether the entity tags a caller sent name the current version. A request takes them with an `[IfMatch]` member that is a list, such as `IReadOnlyList<long>?`, because `If-Match` may name several versions and the change is allowed when any of them is the current one.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public static class EntityTags
{
    // ...
}
```

## Methods

- [ContainsEntityTag(IEnumerable<T>, T)](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/entitytags/methods.md#containsentitytag-ienumerable-t-t) : `bool` `extension` -- Whether the current version is among the entity tags.
- [ContainsEntityTag(IEnumerable<byte[]>, byte[]?)](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/entitytags/methods.md#containsentitytag-ienumerable-byte-byte) : `bool` `extension` -- Whether the current version, kept as bytes such as a row version, is among the entity tags.
- [ContainsEntityTag(IEnumerable<string>, string?)](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/entitytags/methods.md#containsentitytag-ienumerable-string-string) : `bool` `extension` -- Whether the current version, kept as text, is among the entity tags. The quotes and the weak prefix of an entity tag ( `"abc"`, `W/"abc"`) don't count on either side, as a caller without HTTP may send the text it read.

## Examples

```csharp
// Without a null check a request that names no version is refused.
if (request.IfMatch is { } tags && !tags.ContainsEntityTag(rocket.Version)) return new PreconditionFailed();
```
