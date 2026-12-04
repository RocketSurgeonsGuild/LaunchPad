# ObjectValidators Methods

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation.md)
- Type: [ObjectValidators](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/objectvalidators.md)
- Kind: `Methods`
- Members: `1`

Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/objectvalidator.md) of a type among those registered.

<a id="find"></a>
<a id="find-type"></a>

## Find(Type)

- Name: `Find(Type)`
- Modifiers: `nullable`
- Returns: [ObjectValidator?](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/objectvalidator.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ObjectValidator.cs#L93-L98)

Finds the validator of a type: its own, or that of the nearest base class that has one.

```csharp
public sealed class ObjectValidators
{
    public ObjectValidator? Find(
        Type type)
    {
        // ...
    }
}
```

## Parameters

- `type` (`Type`)
  The type of the value to validate.

## Returns

[ObjectValidator?](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/objectvalidator.md) -- The validator, or `null` when neither the type nor a base class has rules.
