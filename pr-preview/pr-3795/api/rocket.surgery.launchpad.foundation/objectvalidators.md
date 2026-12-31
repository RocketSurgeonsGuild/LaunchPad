# ObjectValidators

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1771`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/foundation/src/Foundation/Validation/ObjectValidator.cs)

Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ObjectValidators
{
    // ...
}
```

## Constructors

- [ObjectValidators(IEnumerable<ObjectValidator>)](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation/objectvalidators/constructors.md#constructor-ienumerable-objectvalidator) -- Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

## Methods

- [Find(Type)](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation/objectvalidators/methods.md#find-type) : [ObjectValidator?](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation/objectvalidator.md) -- Finds the validator of a type: its own, or that of the nearest base class that has one.
