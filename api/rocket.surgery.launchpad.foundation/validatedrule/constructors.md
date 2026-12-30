# ValidatedRule Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedRule](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Kind: `Constructors`
- Members: `1`

One rule of a member.

<a id="constructor"></a>
<a id="constructor-string-ireadonlylist-string-bool-bool"></a>

## ValidatedRule(string, IReadOnlyList<string>, bool, bool)

- Name: `Constructor(string, IReadOnlyList<string>, bool, bool)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.874f8ab4c24c3dd1e209caa1d859b1fe1d0f4a15/src/Foundation/Validation/ValidationManifest.cs#L56)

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
