# ObjectValidators Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.md)
- Type: [ObjectValidators](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/objectvalidators.md)
- Kind: `Constructors`
- Members: `1`

Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

<a id="constructor"></a>
<a id="constructor-ienumerable-objectvalidator"></a>

## ObjectValidators(IEnumerable<ObjectValidator>)

- Name: `Constructor(IEnumerable<ObjectValidator>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2c2f48de87432074434a9589b1f2c44f0fc87234/foundation/src/Foundation/Validation/ObjectValidator.cs#L82-L84)

Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

```csharp
public sealed class ObjectValidators
{
    public ObjectValidators(
        IEnumerable<ObjectValidator> validators)
    {
        // ...
    }
}
```

## Parameters

- `validators` ([IEnumerable<ObjectValidator>](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/objectvalidator.md))
  Every registered [ObjectValidator](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/objectvalidator.md).
