# PrecisionScaleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.514`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.48d2c3596b1a390875a2d99df013ca80bec778a2/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

The member, a decimal, must fit a precision and a scale.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Rules;

public sealed class PrecisionScaleAttribute
    : Rocket.Surgery.LaunchPad.Validation.Rules.RuleAttribute
{
    // ...
}
```

## Constructors

- [PrecisionScaleAttribute(int, int)](/LaunchPad/api/rocket.surgery.launchpad.foundation/precisionscaleattribute/constructors.md#constructor-int-int) -- The member, a decimal, must fit a precision and a scale.

## Properties

- [Precision](/LaunchPad/api/rocket.surgery.launchpad.foundation/precisionscaleattribute/properties.md#precision) : `int` `get` -- The most digits it may have.
- [Scale](/LaunchPad/api/rocket.surgery.launchpad.foundation/precisionscaleattribute/properties.md#scale) : `int` `get` -- The most of them that may follow the decimal point.
