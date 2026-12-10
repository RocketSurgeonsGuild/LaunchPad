# ValidationManifest

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3415/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1341`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3415-merge.Sha.c4c4948a12b9cb1b1a42807e607418f9095baff1/src/Foundation/Validation/ValidationManifest.cs)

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

- [ValidationManifest(Type, ValidatedMember[])](/LaunchPad/pr-preview/pr-3415/api/rocket.surgery.launchpad.foundation/validationmanifest/constructors.md#constructor-type-validatedmember) -- The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

## Properties

- [Members](/LaunchPad/pr-preview/pr-3415/api/rocket.surgery.launchpad.foundation/validationmanifest/properties.md#members) : [IReadOnlyList<ValidatedMember>](/LaunchPad/pr-preview/pr-3415/api/rocket.surgery.launchpad.foundation/validatedmember.md) `get` -- Its members that have rules.
- [Type](/LaunchPad/pr-preview/pr-3415/api/rocket.surgery.launchpad.foundation/validationmanifest/properties.md#type) : `Type` `get` -- The type validated.
