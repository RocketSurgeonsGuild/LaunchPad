# MinLengthAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation.md)
- Type: [MinLengthAttribute](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/minlengthattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a string or a collection, must have at least this many characters or items.

<a id="constructor"></a>
<a id="constructor-int"></a>

## MinLengthAttribute(int)

- Name: `Constructor(int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/Rules/RuleAttributes.cs#L214-L219)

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
