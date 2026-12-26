# ObjectValidators

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1428`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3527-merge.Sha.82ef412db22c5c1a4bc2f3df1901856eb3e5ba2c/src/Foundation/Validation/ObjectValidator.cs)

Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ObjectValidators
{
    // ...
}
```

## Constructors

- [ObjectValidators(IEnumerable<ObjectValidator>)](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.foundation/objectvalidators/constructors.md#constructor-ienumerable-objectvalidator) -- Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

## Methods

- [Find(Type)](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.foundation/objectvalidators/methods.md#find-type) : [ObjectValidator?](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.foundation/objectvalidator.md) -- Finds the validator of a type: its own, or that of the nearest base class that has one.
