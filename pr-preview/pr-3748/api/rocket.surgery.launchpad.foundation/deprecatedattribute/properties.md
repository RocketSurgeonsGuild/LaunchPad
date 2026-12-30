# DeprecatedAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation.md)
- Type: [DeprecatedAttribute](/LaunchPad/pr-preview/pr-3748/api/rocket.surgery.launchpad.foundation/deprecatedattribute.md)
- Kind: `Properties`
- Members: `3`

The dates of a deprecated operation: on an `[Obsolete]` request, the generated HTTP servers send its `Deprecation` header, and its `Sunset` and `Link` headers when they are given, in place of the policies of its API version. The OpenAPI document states them as `x-deprecation-date`, `x-sunset-date` and the operation's `externalDocs`. On an `[Obsolete]` event, the AsyncAPI document states them the same way.

<a id="date"></a>

## Date

- Name: `Date`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3748-merge.Sha.9a28f4fd57ff0efd74de41452e1f7db2987878dd/foundation/src/Foundation/DeprecatedAttribute.cs#L21)

The day the operation is deprecated from, `yyyy-MM-dd`, at midnight UTC.

```csharp
public string Date { get; }
```

<a id="link"></a>

## Link

- Name: `Link`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3748-merge.Sha.9a28f4fd57ff0efd74de41452e1f7db2987878dd/foundation/src/Foundation/DeprecatedAttribute.cs)

Where a caller reads about the deprecation and what replaces the operation.

```csharp
public string? Link { get; set; }
```

<a id="sunset"></a>

## Sunset

- Name: `Sunset`
- Modifiers: `nullable` `get; set`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3748-merge.Sha.9a28f4fd57ff0efd74de41452e1f7db2987878dd/foundation/src/Foundation/DeprecatedAttribute.cs)

The day the operation stops answering, `yyyy-MM-dd`, at midnight UTC; none when it isn't known yet.

```csharp
public string? Sunset { get; set; }
```
