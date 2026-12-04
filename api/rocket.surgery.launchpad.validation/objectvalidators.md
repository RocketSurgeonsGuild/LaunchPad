# ObjectValidators

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-beta.493`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/ObjectValidator.cs)

Finds the [ObjectValidator](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator.md) of a type among those registered.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ObjectValidators
{
    // ...
}
```

## Constructors

- [ObjectValidators(IEnumerable<ObjectValidator>)](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidators/constructors.md#constructor-ienumerable-objectvalidator) -- Finds the [ObjectValidator](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator.md) of a type among those registered.

## Methods

- [Find(Type)](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidators/methods.md#find-type) : [ObjectValidator?](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator.md) -- Finds the validator of a type: its own, or that of the nearest base class that has one.
