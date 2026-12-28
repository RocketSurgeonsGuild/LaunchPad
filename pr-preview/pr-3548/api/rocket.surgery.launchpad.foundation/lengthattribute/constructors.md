# LengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3548/api/rocket.surgery.launchpad.foundation.md)
- Type: [LengthAttribute](/LaunchPad/pr-preview/pr-3548/api/rocket.surgery.launchpad.foundation/lengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have a number of characters or items between two bounds.

<a id="constructor"></a>
<a id="constructor-int-int"></a>

## LengthAttribute(int, int)

- Name: `Constructor(int, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3548-merge.Sha.8f2c3439e3549aba39c66428cbac8f8a7e9b701f/src/Foundation/Validation/Rules/RuleAttributes.cs#L243-L253)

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
