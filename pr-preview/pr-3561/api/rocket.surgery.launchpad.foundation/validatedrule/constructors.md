# ValidatedRule Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedRule](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Kind: `Constructors`
- Members: `1`

One rule of a member.

<a id="constructor"></a>
<a id="constructor-string-ireadonlylist-string-bool-bool"></a>

## ValidatedRule(string, IReadOnlyList<string>, bool, bool)

- Name: `Constructor(string, IReadOnlyList<string>, bool, bool)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/Foundation/Validation/ValidationManifest.cs#L56)

One rule of a member.

```csharp
public record ValidatedRule
{
    public ValidatedRule(
        string Name,
        IReadOnlyList<string> Arguments,
        bool ForEachItem,
        bool IsConditional)
    {
        // ...
    }
}
```

## Parameters

- `Name` (`string`)
  The rule: `MaxLength`.
- `Arguments` (`IReadOnlyList<string>`)
  Its arguments as they were written: a number, a string in quotes, or an expression.
- `ForEachItem` (`bool`)
  Whether the rule is about each item of the member, a collection.
- `IsConditional` (`bool`)
  Whether a value that does not meet the rule may still be accepted: the rule has a condition, or is not an error.
