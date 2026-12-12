# ObjectValidators Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation.md)
- Type: [ObjectValidators](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation/objectvalidators.md)
- Kind: `Methods`
- Members: `1`

Finds the [ObjectValidator](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a type among those registered.

<a id="find"></a>
<a id="find-type"></a>

## Find(Type)

- Name: `Find(Type)`
- Modifiers: `nullable`
- Returns: [ObjectValidator?](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation/objectvalidator.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3421-merge.Sha.05e74428d43416e86a99d66983e2869b30f5d596/src/Foundation/Validation/ObjectValidator.cs#L93-L98)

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

[ObjectValidator?](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation/objectvalidator.md) -- The validator, or `null` when neither the type nor a base class has rules.
