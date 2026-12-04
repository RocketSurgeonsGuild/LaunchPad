# ValidatedMember

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-beta.493`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/ValidationManifest.cs)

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

- [ValidatedMember(string, string[])](/LaunchPad/api/rocket.surgery.launchpad.validation/validatedmember/constructors.md#constructor-string-string) -- A member and its rules.

## Properties

- [Name](/LaunchPad/api/rocket.surgery.launchpad.validation/validatedmember/properties.md#name) : `string` `get` -- The member's name.
- [Rules](/LaunchPad/api/rocket.surgery.launchpad.validation/validatedmember/properties.md#rules) : [IReadOnlyList<ValidatedRule>](/LaunchPad/api/rocket.surgery.launchpad.validation/validatedrule.md) `get` -- The rules.
