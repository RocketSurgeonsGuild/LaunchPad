# MaxLengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3412/api/rocket.surgery.launchpad.foundation.md)
- Type: [MaxLengthAttribute](/LaunchPad/pr-preview/pr-3412/api/rocket.surgery.launchpad.foundation/maxlengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have at most this many characters or items.

<a id="constructor"></a>
<a id="constructor-int"></a>

## MaxLengthAttribute(int)

- Name: `Constructor(int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3412-merge.Sha.cc8e0fecc7bf5821c43bd613d8b77614716cb373/src/Foundation/Validation/Rules/RuleAttributes.cs#L228-L233)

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
