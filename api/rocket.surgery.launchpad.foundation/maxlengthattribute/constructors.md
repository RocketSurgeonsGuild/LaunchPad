# MaxLengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [MaxLengthAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/maxlengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have at most this many characters or items.

<a id="constructor"></a>
<a id="constructor-int"></a>

## MaxLengthAttribute(int)

- Name: `Constructor(int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.c309df2b387375ac2a6c14214520ec285c6289c4/src/Foundation/Validation/Rules/RuleAttributes.cs#L228-L233)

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
