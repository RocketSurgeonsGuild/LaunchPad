# LengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3439/api/rocket.surgery.launchpad.foundation.md)
- Type: [LengthAttribute](/LaunchPad/pr-preview/pr-3439/api/rocket.surgery.launchpad.foundation/lengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have a number of characters or items between two bounds.

<a id="constructor"></a>
<a id="constructor-int-int"></a>

## LengthAttribute(int, int)

- Name: `Constructor(int, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3439-merge.Sha.71abd88f7d3d9734b13ff3844294fe8eb1e3f968/src/Foundation/Validation/Rules/RuleAttributes.cs#L243-L253)

The member, a string or a collection, must have a number of characters or items between two bounds.

```csharp
public sealed class LengthAttribute
{
    public LengthAttribute(
        int min,
        int max)
    {
        // ...
    }
}
```

## Parameters

- `min` (`int`)
  The least it may have.
- `max` (`int`)
  The most it may have.
