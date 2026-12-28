# MatchesAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.foundation.md)
- Type: [MatchesAttribute](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.foundation/matchesattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string, must match a regular expression.

<a id="constructor"></a>
<a id="constructor-string"></a>

## MatchesAttribute(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3519-merge.Sha.dc30c5060cadc2f1084c66cf01cba0dcfe9eb174/src/Foundation/Validation/Rules/RuleAttributes.cs#L302-L308)

The member, a string, must match a regular expression.

```csharp
public sealed class MatchesAttribute
{
    public MatchesAttribute(
        string pattern)
    {
        // ...
    }
}
```

## Parameters

- `pattern` (`string`)
  The pattern. The validator holds it as a `RegularExpressions.Regex`, interpreted: a pattern in an attribute is out of the regular expression generator's reach.
