# MinLengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3770/api/rocket.surgery.launchpad.foundation.md)
- Type: [MinLengthAttribute](/LaunchPad/pr-preview/pr-3770/api/rocket.surgery.launchpad.foundation/minlengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have at least this many characters or items.

<a id="constructor"></a>
<a id="constructor-int"></a>

## MinLengthAttribute(int)

- Name: `Constructor(int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3770-merge.Sha.85db78c7a1f9157444b2869a22de6baac12f7a2c/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L214-L219)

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
