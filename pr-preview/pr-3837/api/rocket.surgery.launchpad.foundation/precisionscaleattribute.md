# PrecisionScaleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3837-merge.Sha.5a342e3c4802c064c5c717d0a5a555ec2b462d03/foundation/src/Foundation/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.foundation/ruleattribute.md)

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

- [PrecisionScaleAttribute(int, int)](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.foundation/precisionscaleattribute/constructors.md#constructor-int-int) -- The member, a decimal, must fit a precision and a scale.

## Properties

- [Precision](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.foundation/precisionscaleattribute/properties.md#precision) : `int` `get` -- The most digits it may have.
- [Scale](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.foundation/precisionscaleattribute/properties.md#scale) : `int` `get` -- The most of them that may follow the decimal point.
