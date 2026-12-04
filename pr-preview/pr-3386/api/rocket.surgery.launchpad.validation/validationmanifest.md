# ValidationManifest

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1336`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3386-merge.Sha.50c3295b144fdb13ae78e5e431dd3431c637845e/src/Validation/ValidationManifest.cs)

The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ValidationManifest
{
    // ...
}
```

## Constructors

- [ValidationManifest(Type, ValidatedMember[])](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationmanifest/constructors.md#constructor-type-validatedmember) -- The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

## Properties

- [Members](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationmanifest/properties.md#members) : [IReadOnlyList<ValidatedMember>](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validatedmember.md) `get` -- Its members that have rules.
- [Type](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/validationmanifest/properties.md#type) : `Type` `get` -- The type validated.
