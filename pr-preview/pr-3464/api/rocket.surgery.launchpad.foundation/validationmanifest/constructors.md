# ValidationManifest Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3464/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationManifest](/LaunchPad/pr-preview/pr-3464/api/rocket.surgery.launchpad.foundation/validationmanifest.md)
- Kind: `Constructors`
- Members: `1`

The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

<a id="constructor"></a>
<a id="constructor-type-validatedmember"></a>

## ValidationManifest(Type, ValidatedMember[])

- Name: `Constructor(Type, ValidatedMember[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3464-merge.Sha.f99e06a3930f49b22cc59bc7670930994a182b60/src/Foundation/Validation/ValidationManifest.cs#L13-L23)

The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

```csharp
public sealed class ValidationManifest
{
    public ValidationManifest(
        Type type,
        params ValidatedMember[] members)
    {
        // ...
    }
}
```

## Parameters

- `type` (`Type`)
  The type validated.
- `members` (`ValidatedMember[]`)
  Its members that have rules.
