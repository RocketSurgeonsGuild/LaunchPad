# ObjectValidators Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Type: [ObjectValidators](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidators.md)
- Kind: `Constructors`
- Members: `1`

Finds the [ObjectValidator](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator.md) of a type among those registered.

<a id="constructor"></a>
<a id="constructor-ienumerable-objectvalidator"></a>

## ObjectValidators(IEnumerable<ObjectValidator>)

- Name: `Constructor(IEnumerable<ObjectValidator>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/ObjectValidator.cs#L82-L84)

Finds the [ObjectValidator](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator.md) of a type among those registered.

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

- `validators` ([IEnumerable<ObjectValidator>](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator.md))
  Every registered [ObjectValidator](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator.md).
