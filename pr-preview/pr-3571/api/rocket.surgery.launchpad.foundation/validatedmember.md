# ValidatedMember

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1462`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3571-merge.Sha.6a4353e04eab6c3d4821c55ee588d8a04d8069aa/src/Foundation/Validation/ValidationManifest.cs)

A member and its rules.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ValidatedMember
{
    // ...
}
```

## Constructors

- [ValidatedMember(string, string[])](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.foundation/validatedmember/constructors.md#constructor-string-string) -- A member and its rules.

## Properties

- [Name](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.foundation/validatedmember/properties.md#name) : `string` `get` -- The member's name.
- [Rules](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.foundation/validatedmember/properties.md#rules) : [IReadOnlyList<ValidatedRule>](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.foundation/validatedrule.md) `get` -- The rules.
