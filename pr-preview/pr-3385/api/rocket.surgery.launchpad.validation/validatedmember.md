# ValidatedMember

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1334`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/ValidationManifest.cs)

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

- [ValidatedMember(string, string[])](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validatedmember/constructors.md#constructor-string-string) -- A member and its rules.

## Properties

- [Name](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validatedmember/properties.md#name) : `string` `get` -- The member's name.
- [Rules](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validatedmember/properties.md#rules) : [IReadOnlyList<ValidatedRule>](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validatedrule.md) `get` -- The rules.
