# PrecisionScaleAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation.md)
- Type: [PrecisionScaleAttribute](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/precisionscaleattribute.md)
- Kind: `Constructors`
- Members: `1`

The member, a decimal, must fit a precision and a scale.

<a id="constructor"></a>
<a id="constructor-int-int"></a>

## PrecisionScaleAttribute(int, int)

- Name: `Constructor(int, int)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs#L327-L337)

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
