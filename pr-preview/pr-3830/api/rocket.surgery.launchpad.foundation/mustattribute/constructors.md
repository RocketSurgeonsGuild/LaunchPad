# MustAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation.md)
- Type: [MustAttribute](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/mustattribute.md)
- Kind: `Constructors`
- Members: `1`

The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and returns `Boolean`, or a `ValueTask<bool>` for an asynchronous rule.

<a id="constructor"></a>
<a id="constructor-string"></a>

## MustAttribute(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3830-merge.Sha.1a61fa84154b543f7294911efabca922c99cd524/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L346-L351)

The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and returns `Boolean`, or a `ValueTask<bool>` for an asynchronous rule.

```csharp
public sealed class MustAttribute
{
    public MustAttribute(
        string method)
    {
        // ...
    }
}
```

## Parameters

- `method` (`string`)
  The method's name: `nameof(IsAssigned)`.
