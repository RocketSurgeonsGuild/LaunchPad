# ValidationManifest Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidationManifest](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationmanifest.md)
- Kind: `Constructors`
- Members: `1`

The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

<a id="constructor"></a>
<a id="constructor-type-validatedmember"></a>

## ValidationManifest(Type, ValidatedMember[])

- Name: `Constructor(Type, ValidatedMember[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ValidationManifest.cs#L13-L23)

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
