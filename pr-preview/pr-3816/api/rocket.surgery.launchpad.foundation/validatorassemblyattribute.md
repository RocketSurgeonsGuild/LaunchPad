# ValidatorAssemblyAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3816-merge.Sha.a495d1c17580ed2c3822ea7e76e2e343c0d0ee47/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs)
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

- [ValidatorAssemblyAttribute(Type, string)](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.foundation/validatorassemblyattribute/constructors.md#constructor-type-string) -- On an assembly the generator wrote validators into: the class that registers them, which the assemblies that reference this one call.

## Properties

- [Method](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.foundation/validatorassemblyattribute/properties.md#method) : `string` `get` -- The method's name.
- [Registration](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.foundation/validatorassemblyattribute/properties.md#registration) : `Type` `get` -- The class with the method that registers the assembly's validators.
