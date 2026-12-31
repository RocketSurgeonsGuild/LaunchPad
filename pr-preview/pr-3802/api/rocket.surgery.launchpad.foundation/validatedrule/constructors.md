# ValidatedRule Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedRule](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Kind: `Constructors`
- Members: `1`

One rule of a member.

<a id="constructor"></a>
<a id="constructor-string-ireadonlylist-string-bool-bool"></a>

## ValidatedRule(string, IReadOnlyList<string>, bool, bool)

- Name: `Constructor(string, IReadOnlyList<string>, bool, bool)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3802-merge.Sha.f192051d59085877bfd3f2a467cb6b10fd02b0a1/foundation/src/Foundation/Validation/ValidationManifest.cs#L56)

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
