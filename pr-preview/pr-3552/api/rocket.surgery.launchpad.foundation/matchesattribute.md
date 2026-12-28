# MatchesAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1481`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3552-merge.Sha.937cd0d828b6f765016a96b8afe8fe4963f8720d/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [MatchesAttribute(string)](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation/matchesattribute/constructors.md#constructor-string) -- The member, a string, must match a regular expression.

## Properties

- [Options](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation/matchesattribute/properties.md#options) : `RegexOptions` `get; init` -- The pattern's options.
- [Pattern](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation/matchesattribute/properties.md#pattern) : `string` `get` -- The pattern.
