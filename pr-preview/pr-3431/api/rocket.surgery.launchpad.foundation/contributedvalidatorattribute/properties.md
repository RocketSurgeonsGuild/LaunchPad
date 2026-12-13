# ContributedValidatorAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3431/api/rocket.surgery.launchpad.foundation.md)
- Type: [ContributedValidatorAttribute](/LaunchPad/pr-preview/pr-3431/api/rocket.surgery.launchpad.foundation/contributedvalidatorattribute.md)
- Kind: `Properties`
- Members: `2`

On an assembly that declares rules for a type of another assembly: the validator the generator wrote for them. The assemblies that reference this one run it with the type's other validators.

<a id="type"></a>

## Type

- Name: `Type`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3431-merge.Sha.1d9195bdf7da54a0021591835c5de4ea0acb730d/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L96)

The type validated.

```csharp
public Type Type { get; }
```

<a id="validator"></a>

## Validator

- Name: `Validator`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3431-merge.Sha.1d9195bdf7da54a0021591835c5de4ea0acb730d/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L101)

The validator with the rules this assembly declares for it.

```csharp
public Type Validator { get; }
```
