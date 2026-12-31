# ObjectValidators

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/foundation/src/Foundation/Validation/ObjectValidator.cs)

Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ObjectValidators
{
    // ...
}
```

## Constructors

- [ObjectValidators(IEnumerable<ObjectValidator>)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/objectvalidators/constructors.md#constructor-ienumerable-objectvalidator) -- Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

## Methods

- [Find(Type)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/objectvalidators/methods.md#find-type) : [ObjectValidator?](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/objectvalidator.md) -- Finds the validator of a type: its own, or that of the nearest base class that has one.
