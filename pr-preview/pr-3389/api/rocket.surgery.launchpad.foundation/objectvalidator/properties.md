# ObjectValidator Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3389/api/rocket.surgery.launchpad.foundation.md)
- Type: [ObjectValidator](/LaunchPad/pr-preview/pr-3389/api/rocket.surgery.launchpad.foundation/objectvalidator.md)
- Kind: `Properties`
- Members: `1`

Validates a value whose type is known only at run time, with the validator registered for that type: what a form component has when all it is given is the model. The registration the generator writes adds one for every validated type, so finding it takes no reflection.

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `abstract` `get`
- Returns: `Type`

The type validated.

```csharp
public abstract Type Type { get; }
```
