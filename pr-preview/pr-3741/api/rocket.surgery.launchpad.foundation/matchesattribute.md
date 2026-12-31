# MatchesAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.f6a0ddecaee78f6f48d5d3d98c410a19e34795f8/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

## Remarks

The pattern is checked the way the published documents state it, as an ECMA-262 expression: `\d` is 0 to 9, and `$` is the end of the value only. One ECMA-262 can't express is left out of them (LPAD3113).

## Constructors

- [MatchesAttribute(string)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/matchesattribute/constructors.md#constructor-string) -- The member, a string, must match a regular expression.

## Properties

- [Options](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/matchesattribute/properties.md#options) : `RegexOptions` `get; init` -- The pattern's options.
- [Pattern](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/matchesattribute/properties.md#pattern) : `string` `get` -- The pattern.
