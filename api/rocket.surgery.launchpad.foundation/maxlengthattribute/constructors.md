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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.293b4b9e453d047b975e8a056f39fedf433fd590/src/Foundation/Validation/Rules/RuleAttributes.cs#L228-L233)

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
