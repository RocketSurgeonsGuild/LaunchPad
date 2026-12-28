# MaxLengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3535/api/rocket.surgery.launchpad.foundation.md)
- Type: [MaxLengthAttribute](/LaunchPad/pr-preview/pr-3535/api/rocket.surgery.launchpad.foundation/maxlengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have at most this many characters or items.

<a id="constructor"></a>
<a id="constructor-int"></a>

## MaxLengthAttribute(int)

- Name: `Constructor(int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3535-merge.Sha.adb50e01dfa8fe3ac64df6d64ef5d313c16d3418/src/Foundation/Validation/Rules/RuleAttributes.cs#L228-L233)

The member, a string or a collection, must have at most this many characters or items.

```csharp
public sealed class MaxLengthAttribute
{
    public MaxLengthAttribute(
        int max)
    {
        // ...
    }
}
```

## Parameters

- `max` (`int`)
  The length.
