# ValidatorAssemblyAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatorAssemblyAttribute](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.foundation/validatorassemblyattribute.md)
- Kind: `Properties`
- Members: `2`

On an assembly the generator wrote validators into: the class that registers them, which the assemblies that reference this one call.

<a id="method"></a>

## Method

- Name: `Method`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L79)

The method's name.

```csharp
public string Method { get; }
```

<a id="registration"></a>

## Registration

- Name: `Registration`
- Modifiers: `get`
- Returns: `Type`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L74)

The class with the method that registers the assembly's validators.

```csharp
public Type Registration { get; }
```
