# ExclusiveBetweenAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation.md)
- Type: [ExclusiveBetweenAttribute](/LaunchPad/pr-preview/pr-3382/api/rocket.surgery.launchpad.validation/exclusivebetweenattribute.md)
- Kind: `Constructors`
- Members: `1`

The member must be between two constants, neither of which it may equal.

<a id="constructor"></a>
<a id="constructor-object-object"></a>

## ExclusiveBetweenAttribute(object, object)

- Name: `Constructor(object, object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3382-merge.Sha.ff1996587d575af8e399654e3affe1b188be58bb/src/Validation/Rules/RuleAttributes.cs#L283-L293)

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
