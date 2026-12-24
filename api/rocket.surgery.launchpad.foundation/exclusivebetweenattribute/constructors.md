# ExclusiveBetweenAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [ExclusiveBetweenAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute.md)
- Kind: `Constructors`
- Members: `1`

The member must be between two constants, neither of which it may equal.

<a id="constructor"></a>
<a id="constructor-object-object"></a>

## ExclusiveBetweenAttribute(object, object)

- Name: `Constructor(object, object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.329b42bc566d6b91c5f466080573b07b92c9aaa2/src/Foundation/Validation/Rules/RuleAttributes.cs#L283-L293)

The member must be between two constants, neither of which it may equal.

```csharp
public sealed class ExclusiveBetweenAttribute
{
    public ExclusiveBetweenAttribute(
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
