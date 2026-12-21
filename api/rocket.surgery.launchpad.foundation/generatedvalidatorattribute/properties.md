# GeneratedValidatorAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [GeneratedValidatorAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/generatedvalidatorattribute.md)
- Kind: `Properties`
- Members: `1`

On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.2fc5e8636e0ad427554b089f911458ecfd06ce4c/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L18)

The type validated.

```csharp
public Type Type { get; }
```
