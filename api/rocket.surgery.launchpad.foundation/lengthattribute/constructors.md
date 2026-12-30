# LengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [LengthAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/lengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have a number of characters or items between two bounds.

<a id="constructor"></a>
<a id="constructor-int-int"></a>

## LengthAttribute(int, int)

- Name: `Constructor(int, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.be8e9a7878d5fc35aa35b2f6d7f202854aa8975b/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L243-L253)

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
