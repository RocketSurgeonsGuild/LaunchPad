# MinLengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.foundation.md)
- Type: [MinLengthAttribute](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.foundation/minlengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have at least this many characters or items.

<a id="constructor"></a>
<a id="constructor-int"></a>

## MinLengthAttribute(int)

- Name: `Constructor(int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L214-L219)

The member, a string or a collection, must have at least this many characters or items.

```csharp
public sealed class MinLengthAttribute
{
    public MinLengthAttribute(
        int min)
    {
        // ...
    }
}
```

## Parameters

- `min` (`int`)
  The length.
