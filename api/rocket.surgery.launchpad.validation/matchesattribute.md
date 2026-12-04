# MatchesAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-beta.493`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/ruleattribute.md)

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

- [MatchesAttribute(string)](/LaunchPad/api/rocket.surgery.launchpad.validation/matchesattribute/constructors.md#constructor-string) -- The member, a string, must match a regular expression.

## Properties

- [Options](/LaunchPad/api/rocket.surgery.launchpad.validation/matchesattribute/properties.md#options) : `RegexOptions` `get; init` -- The pattern's options.
- [Pattern](/LaunchPad/api/rocket.surgery.launchpad.validation/matchesattribute/properties.md#pattern) : `string` `get` -- The pattern.
