# MinLengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation.md)
- Type: [MinLengthAttribute](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/minlengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have at least this many characters or items.

<a id="constructor"></a>
<a id="constructor-int"></a>

## MinLengthAttribute(int)

- Name: `Constructor(int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.f6a0ddecaee78f6f48d5d3d98c410a19e34795f8/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L214-L219)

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
