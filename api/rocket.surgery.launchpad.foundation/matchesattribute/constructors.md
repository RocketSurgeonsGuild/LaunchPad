# MatchesAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [MatchesAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/matchesattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string, must match a regular expression.

<a id="constructor"></a>
<a id="constructor-string"></a>

## MatchesAttribute(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.e2e0f13b69b4c9d0b2a5aa2d6760e329790b2c91/src/Foundation/Validation/Rules/RuleAttributes.cs#L302-L308)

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
