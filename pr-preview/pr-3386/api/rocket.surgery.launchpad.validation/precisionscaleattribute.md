# PrecisionScaleAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1349`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Rules`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3386-merge.Sha.13067ed179975e0ecd902562eb03d727fc8284ff/src/Validation/Rules/RuleAttributes.cs)
- Inherits: [RuleAttribute](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/ruleattribute.md)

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

- [PrecisionScaleAttribute(int, int)](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/precisionscaleattribute/constructors.md#constructor-int-int) -- The member, a decimal, must fit a precision and a scale.

## Properties

- [Precision](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/precisionscaleattribute/properties.md#precision) : `int` `get` -- The most digits it may have.
- [Scale](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/precisionscaleattribute/properties.md#scale) : `int` `get` -- The most of them that may follow the decimal point.
