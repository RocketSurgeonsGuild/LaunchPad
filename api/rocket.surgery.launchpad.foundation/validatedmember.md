# ValidatedMember

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.631`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.694e76e1cb14df1055395b0f3d6adeb31486da9d/src/Foundation/Validation/ValidationManifest.cs)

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

- [ValidatedMember(string, string[])](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedmember/constructors.md#constructor-string-string) -- A member and its rules.

## Properties

- [Name](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedmember/properties.md#name) : `string` `get` -- The member's name.
- [Rules](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedmember/properties.md#rules) : [IReadOnlyList<ValidatedRule>](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedrule.md) `get` -- The rules.
