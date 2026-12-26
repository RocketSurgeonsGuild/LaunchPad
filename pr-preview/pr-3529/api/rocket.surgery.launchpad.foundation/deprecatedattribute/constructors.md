# DeprecatedAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3529/api/rocket.surgery.launchpad.foundation.md)
- Type: [DeprecatedAttribute](/LaunchPad/pr-preview/pr-3529/api/rocket.surgery.launchpad.foundation/deprecatedattribute.md)
- Kind: `Constructors`
- Members: `1`

The dates of a deprecated operation: on an `[Obsolete]` request, the generated HTTP servers send its `Deprecation` header, and its `Sunset` and `Link` headers when they are given, in place of the policies of its API version. The OpenAPI document states them as `x-deprecation-date`, `x-sunset-date` and the operation's `externalDocs`.

<a id="constructor"></a>
<a id="constructor-string"></a>

## DeprecatedAttribute(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3529-merge.Sha.da3fe8d03717a72016dec47a9ec7f740b76b1f80/src/Foundation/DeprecatedAttribute.cs#L16-L20)

The dates of a deprecated operation: on an `[Obsolete]` request, the generated HTTP servers send its `Deprecation` header, and its `Sunset` and `Link` headers when they are given, in place of the policies of its API version. The OpenAPI document states them as `x-deprecation-date`, `x-sunset-date` and the operation's `externalDocs`.

```csharp
public sealed class DeprecatedAttribute
{
    public DeprecatedAttribute(
        string date)
    {
        // ...
    }
}
```

## Parameters

- `date` (`string`)
  The day the operation is deprecated from, `yyyy-MM-dd`, at midnight UTC.

## Remarks

Each date is a day, `yyyy-MM-dd`, read as midnight UTC. The request must also be `[Obsolete]` (LPAD1052), the dates must parse and the sunset may not come before the deprecation (LPAD1053). The headers need Asp.Versioning.Http (LPAD1054).
