# MatchesAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [MatchesAttribute(string)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/matchesattribute/constructors.md#constructor-string) -- The member, a string, must match a regular expression.

## Properties

- [Options](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/matchesattribute/properties.md#options) : `RegexOptions` `get; init` -- The pattern's options.
- [Pattern](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.foundation/matchesattribute/properties.md#pattern) : `string` `get` -- The pattern.
