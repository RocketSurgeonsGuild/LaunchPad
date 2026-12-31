# ExclusiveBetweenAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation.md)
- Type: [ExclusiveBetweenAttribute](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/exclusivebetweenattribute.md)
- Kind: `Constructors`
- Members: `1`

The member must be between two constants, neither of which it may equal.

<a id="constructor"></a>
<a id="constructor-object-object"></a>

## ExclusiveBetweenAttribute(object, object)

- Name: `Constructor(object, object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3831-merge.Sha.b0a6fd66c8e9fdf4baec23597d62b9fcbbc18ae5/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L283-L293)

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
