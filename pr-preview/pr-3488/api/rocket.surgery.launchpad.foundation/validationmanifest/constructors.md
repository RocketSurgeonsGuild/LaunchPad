# ValidationManifest Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3488/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationManifest](/LaunchPad/pr-preview/pr-3488/api/rocket.surgery.launchpad.foundation/validationmanifest.md)
- Kind: `Constructors`
- Members: `1`

The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

<a id="constructor"></a>
<a id="constructor-type-validatedmember"></a>

## ValidationManifest(Type, ValidatedMember[])

- Name: `Constructor(Type, ValidatedMember[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3488-merge.Sha.587ab7da562f67908e12cd9139270b0f8290a62b/src/Foundation/Validation/ValidationManifest.cs#L13-L23)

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
