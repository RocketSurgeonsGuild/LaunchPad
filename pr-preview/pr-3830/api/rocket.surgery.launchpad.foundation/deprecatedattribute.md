# DeprecatedAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1558`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3830-merge.Sha.1a61fa84154b543f7294911efabca922c99cd524/foundation/src/Foundation/DeprecatedAttribute.cs)
- Inherits: `Attribute`

The dates of a deprecated operation: on an `[Obsolete]` request, the generated HTTP servers send its `Deprecation` header, and its `Sunset` and `Link` headers when they are given, in place of the policies of its API version. The OpenAPI document states them as `x-deprecation-date`, `x-sunset-date` and the operation's `externalDocs`. On an `[Obsolete]` event, the AsyncAPI document states them the same way.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed class DeprecatedAttribute
    : System.Attribute
{
    // ...
}
```

## Remarks

Each date is a day, `yyyy-MM-dd`, read as midnight UTC. The request must also be `[Obsolete]` (LPAD1052), the dates must parse and the sunset may not come before the deprecation (LPAD1053). The headers need Asp.Versioning.Http (LPAD1054).

## Constructors

- [DeprecatedAttribute(string)](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/deprecatedattribute/constructors.md#constructor-string) -- The dates of a deprecated operation: on an `[Obsolete]` request, the generated HTTP servers send its `Deprecation` header, and its `Sunset` and `Link` headers when they are given, in place of the policies of its API version. The OpenAPI document states them as `x-deprecation-date`, `x-sunset-date` and the operation's `externalDocs`. On an `[Obsolete]` event, the AsyncAPI document states them the same way.

## Properties

- [Date](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/deprecatedattribute/properties.md#date) : `string` `get` -- The day the operation is deprecated from, `yyyy-MM-dd`, at midnight UTC.
- [Link](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/deprecatedattribute/properties.md#link) : `string?` `get; set` -- Where a caller reads about the deprecation and what replaces the operation.
- [Sunset](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/deprecatedattribute/properties.md#sunset) : `string?` `get; set` -- The day the operation stops answering, `yyyy-MM-dd`, at midnight UTC; none when it isn't known yet.
