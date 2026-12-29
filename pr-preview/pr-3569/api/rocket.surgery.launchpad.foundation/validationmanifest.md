# ValidationManifest

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1459`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3569-merge.Sha.b7140f03c27c2412d81ba635c550cd72de749e93/src/Foundation/Validation/ValidationManifest.cs)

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

- [ValidationManifest(Type, ValidatedMember[])](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation/validationmanifest/constructors.md#constructor-type-validatedmember) -- The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.

## Properties

- [Members](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation/validationmanifest/properties.md#members) : [IReadOnlyList<ValidatedMember>](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation/validatedmember.md) `get` -- Its members that have rules.
- [Type](/LaunchPad/pr-preview/pr-3569/api/rocket.surgery.launchpad.foundation/validationmanifest/properties.md#type) : `Type` `get` -- The type validated.
