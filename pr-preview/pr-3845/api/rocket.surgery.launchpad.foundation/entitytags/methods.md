# EntityTags Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.foundation.md)
- Type: [EntityTags](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.foundation/entitytags.md)
- Kind: `Methods`
- Members: `3`

Asks whether the entity tags a caller sent name the current version. A request takes them with an `[IfMatch]` member that is a list, such as `IReadOnlyList<long>?`, because `If-Match` may name several versions and the change is allowed when any of them is the current one.

<a id="containsentitytag"></a>
<a id="containsentitytag-ienumerable-t-t"></a>

## ContainsEntityTag(IEnumerable<T>, T)

- Name: `ContainsEntityTag(IEnumerable<T>, T)`
- Modifiers: `extension`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3845-merge.Sha.a8068d9df2918cfd5b408940caf8f903f36d8b71/foundation/src/Foundation/EntityTags.cs)

Whether the current version is among the entity tags.

```csharp
public static class EntityTags
{
    public static bool ContainsEntityTag<T>(
        this IEnumerable<T>? tags,
        T current)
    {
        // ...
    }
}
```

## Parameters

- `tags` (`IEnumerable<T>`)
  The entity tags of the request.
- `current` (`T`)
  The version there is now.

## Returns

`bool` -- `true` when one of them equals `current`; never for an empty list or none.

<a id="containsentitytag-ienumerable-byte-byte"></a>

## ContainsEntityTag(IEnumerable<byte[]>, byte[]?)

- Name: `ContainsEntityTag(IEnumerable<byte[]>, byte[]?)`
- Modifiers: `extension`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3845-merge.Sha.a8068d9df2918cfd5b408940caf8f903f36d8b71/foundation/src/Foundation/EntityTags.cs)

Whether the current version, kept as bytes such as a row version, is among the entity tags.

```csharp
public static class EntityTags
{
    public static bool ContainsEntityTag(
        this IEnumerable<byte[]>? tags,
        byte[]? current)
    {
        // ...
    }
}
```

## Parameters

- `tags` (`IEnumerable<byte[]>`)
  The entity tags of the request.
- `current` (`byte[]?`)
  The version there is now.

## Returns

`bool` -- `true` when one of them has the bytes of `current`; never for an empty list or none.

<a id="containsentitytag-ienumerable-string-string"></a>

## ContainsEntityTag(IEnumerable<string>, string?)

- Name: `ContainsEntityTag(IEnumerable<string>, string?)`
- Modifiers: `extension`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3845-merge.Sha.a8068d9df2918cfd5b408940caf8f903f36d8b71/foundation/src/Foundation/EntityTags.cs)

Whether the current version, kept as text, is among the entity tags. The quotes and the weak prefix of an entity tag ( `"abc"`, `W/"abc"`) don't count on either side, as a caller without HTTP may send the text it read.

```csharp
public static class EntityTags
{
    public static bool ContainsEntityTag(
        this IEnumerable<string>? tags,
        string? current)
    {
        // ...
    }
}
```

## Parameters

- `tags` (`IEnumerable<string>`)
  The entity tags of the request.
- `current` (`string?`)
  The version there is now.

## Returns

`bool` -- `true` when one of them has the text of `current`; never for an empty list or none.
