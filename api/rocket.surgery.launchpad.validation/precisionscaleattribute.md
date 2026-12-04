# PrecisionScaleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-beta.493`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/ruleattribute.md)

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

- [PrecisionScaleAttribute(int, int)](/LaunchPad/api/rocket.surgery.launchpad.validation/precisionscaleattribute/constructors.md#constructor-int-int) -- The member, a decimal, must fit a precision and a scale.

## Properties

- [Precision](/LaunchPad/api/rocket.surgery.launchpad.validation/precisionscaleattribute/properties.md#precision) : `int` `get` -- The most digits it may have.
- [Scale](/LaunchPad/api/rocket.surgery.launchpad.validation/precisionscaleattribute/properties.md#scale) : `int` `get` -- The most of them that may follow the decimal point.
