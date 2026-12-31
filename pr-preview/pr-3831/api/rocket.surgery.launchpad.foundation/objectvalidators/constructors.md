# ObjectValidators Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation.md)
- Type: [ObjectValidators](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/objectvalidators.md)
- Kind: `Constructors`
- Members: `1`

Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

<a id="constructor"></a>
<a id="constructor-ienumerable-objectvalidator"></a>

## ObjectValidators(IEnumerable<ObjectValidator>)

- Name: `Constructor(IEnumerable<ObjectValidator>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3831-merge.Sha.b0a6fd66c8e9fdf4baec23597d62b9fcbbc18ae5/foundation/src/Foundation/Validation/ObjectValidator.cs#L107-L109)

Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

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

- `validators` ([IEnumerable<ObjectValidator>](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/objectvalidator.md))
  Every registered [ObjectValidator](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.foundation/objectvalidator.md).
