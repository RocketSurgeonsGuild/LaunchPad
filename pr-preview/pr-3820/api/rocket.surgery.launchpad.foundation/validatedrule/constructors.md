# ValidatedRule Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedRule](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Kind: `Constructors`
- Members: `1`

One rule of a member.

<a id="constructor"></a>
<a id="constructor-string-ireadonlylist-string-bool-bool"></a>

## ValidatedRule(string, IReadOnlyList<string>, bool, bool)

- Name: `Constructor(string, IReadOnlyList<string>, bool, bool)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationManifest.cs#L56)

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
