# MatchesAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation.md)
- Type: [MatchesAttribute](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/matchesattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string, must match a regular expression.

<a id="constructor"></a>
<a id="constructor-string"></a>

## MatchesAttribute(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3393-merge.Sha.ba76dcd4f69892f3602c7c515d5e9ca740292721/src/Validation/Rules/RuleAttributes.cs#L302-L308)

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
