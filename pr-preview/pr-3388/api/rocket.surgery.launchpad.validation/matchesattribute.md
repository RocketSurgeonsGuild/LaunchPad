# MatchesAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1354`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3388-merge.Sha.6512c1273e7ea636676c60f3e658a2e162cc5f33/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation/ruleattribute.md)

The member, a string, must match a regular expression.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class MatchesAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Constructors

- [MatchesAttribute(string)](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation/matchesattribute/constructors.md#constructor-string) -- The member, a string, must match a regular expression.

## Properties

- [Options](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation/matchesattribute/properties.md#options) : `RegexOptions` `get; init` -- The pattern's options.
- [Pattern](/LaunchPad/pr-preview/pr-3388/api/rocket.surgery.launchpad.validation/matchesattribute/properties.md#pattern) : `string` `get` -- The pattern.
