# GeneratedValidatorAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Type: [GeneratedValidatorAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/generatedvalidatorattribute.md)
- Kind: `Properties`
- Members: `1`

On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/GeneratedValidatorAttribute.cs#L18)

The type validated.

```csharp
public Type Type { get; }
```
