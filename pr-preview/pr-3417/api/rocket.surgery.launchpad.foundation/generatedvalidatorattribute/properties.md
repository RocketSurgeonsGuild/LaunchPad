# GeneratedValidatorAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3417/api/rocket.surgery.launchpad.foundation.md)
- Type: [GeneratedValidatorAttribute](/LaunchPad/pr-preview/pr-3417/api/rocket.surgery.launchpad.foundation/generatedvalidatorattribute.md)
- Kind: `Properties`
- Members: `1`

On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3417/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3417-merge.Sha.69ec1de2e389f710014c0b3d0546be4ee567ea5c/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L18)

The type validated.

```csharp
public Type Type { get; }
```
