# LengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation.md)
- Type: [LengthAttribute](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/lengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have a number of characters or items between two bounds.

<a id="constructor"></a>
<a id="constructor-int-int"></a>

## LengthAttribute(int, int)

- Name: `Constructor(int, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L243-L253)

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
