# ValidatorAssemblyAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1329`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3393-merge.Sha.ba76dcd4f69892f3602c7c515d5e9ca740292721/src/Validation/GeneratedValidatorAttribute.cs)
- Inherits: `Attribute`

On an assembly the generator wrote validators into: the class that registers them, which the assemblies that reference this one call.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ValidatorAssemblyAttribute
    : System.Attribute
{
    // ...
}
```

## Constructors

- [ValidatorAssemblyAttribute(Type, string)](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/validatorassemblyattribute/constructors.md#constructor-type-string) -- On an assembly the generator wrote validators into: the class that registers them, which the assemblies that reference this one call.

## Properties

- [Method](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/validatorassemblyattribute/properties.md#method) : `string` `get` -- The method's name.
- [Registration](/LaunchPad/pr-preview/pr-3393/api/rocket.surgery.launchpad.validation/validatorassemblyattribute/properties.md#registration) : `Type` `get` -- The class with the method that registers the assembly's validators.
