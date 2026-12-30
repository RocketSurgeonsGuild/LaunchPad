# InclusiveBetweenAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [InclusiveBetweenAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/inclusivebetweenattribute.md)
- Kind: `Constructors`
- Members: `1`

The member must be between two constants, either of which it may equal.

<a id="constructor"></a>
<a id="constructor-object-object"></a>

## InclusiveBetweenAttribute(object, object)

- Name: `Constructor(object, object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6858f21bb77f2c3be2403620bd380a29e89e8fa1/src/Foundation/Validation/Rules/RuleAttributes.cs#L263-L273)

The member must be between two constants, either of which it may equal.

```csharp
public sealed class InclusiveBetweenAttribute
{
    public InclusiveBetweenAttribute(
        object min,
        object max)
    {
        // ...
    }
}
```

## Parameters

- `min` (`object`)
  The lower bound. A string is parsed as the member's type where that isn't a string.
- `max` (`object`)
  The upper bound.
