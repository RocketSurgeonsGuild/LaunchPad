# PrecisionScaleAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3427/api/rocket.surgery.launchpad.foundation.md)
- Type: [PrecisionScaleAttribute](/LaunchPad/pr-preview/pr-3427/api/rocket.surgery.launchpad.foundation/precisionscaleattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a decimal, must fit a precision and a scale.

<a id="constructor"></a>
<a id="constructor-int-int"></a>

## PrecisionScaleAttribute(int, int)

- Name: `Constructor(int, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3427-merge.Sha.03cf68c4b35584842cc5bc0da421c0576139be3b/src/Foundation/Validation/Rules/RuleAttributes.cs#L323-L333)

The member, a decimal, must fit a precision and a scale.

```csharp
public sealed class PrecisionScaleAttribute
{
    public PrecisionScaleAttribute(
        int precision,
        int scale)
    {
        // ...
    }
}
```

## Parameters

- `precision` (`int`)
  The most digits it may have.
- `scale` (`int`)
  The most of them that may follow the decimal point.
