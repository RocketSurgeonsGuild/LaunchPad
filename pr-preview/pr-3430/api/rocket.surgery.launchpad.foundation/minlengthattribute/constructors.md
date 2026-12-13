# MinLengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3430/api/rocket.surgery.launchpad.foundation.md)
- Type: [MinLengthAttribute](/LaunchPad/pr-preview/pr-3430/api/rocket.surgery.launchpad.foundation/minlengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have at least this many characters or items.

<a id="constructor"></a>
<a id="constructor-int"></a>

## MinLengthAttribute(int)

- Name: `Constructor(int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3430-merge.Sha.f4873cf70328f9e93054ac2712ceec9dde7e01e5/src/Foundation/Validation/Rules/RuleAttributes.cs#L214-L219)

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
