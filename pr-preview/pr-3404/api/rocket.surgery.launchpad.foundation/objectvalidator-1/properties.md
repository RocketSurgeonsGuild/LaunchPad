# ObjectValidator<T> Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3404/api/rocket.surgery.launchpad.foundation.md)
- Type: [ObjectValidator<T>](/LaunchPad/pr-preview/pr-3404/api/rocket.surgery.launchpad.foundation/objectvalidator-1.md)
- Kind: `Properties`
- Members: `1`

The [ObjectValidator](/LaunchPad/pr-preview/pr-3404/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a `T`: it asks the services for the type's `Validation.IValidator`1` and `Validation.IValidateMembers`1`.

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `override` `get`
- Returns: `Type`

The type validated.

```csharp
public override Type Type { get; }
```
