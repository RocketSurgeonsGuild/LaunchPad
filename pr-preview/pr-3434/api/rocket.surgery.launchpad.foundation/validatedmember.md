# ValidatedMember

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3434/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1366`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3434-merge.Sha.d22b06f43f32d16c2ab5b4eb69302b01310e058e/src/Foundation/Validation/ValidationManifest.cs)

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

- [ValidatedMember(string, string[])](/LaunchPad/pr-preview/pr-3434/api/rocket.surgery.launchpad.foundation/validatedmember/constructors.md#constructor-string-string) -- A member and its rules.

## Properties

- [Name](/LaunchPad/pr-preview/pr-3434/api/rocket.surgery.launchpad.foundation/validatedmember/properties.md#name) : `string` `get` -- The member's name.
- [Rules](/LaunchPad/pr-preview/pr-3434/api/rocket.surgery.launchpad.foundation/validatedmember/properties.md#rules) : [IReadOnlyList<ValidatedRule>](/LaunchPad/pr-preview/pr-3434/api/rocket.surgery.launchpad.foundation/validatedrule.md) `get` -- The rules.
