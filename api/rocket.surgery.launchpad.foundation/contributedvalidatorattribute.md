# ContributedValidatorAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.578`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ea7dcd9e006b61e4b9e3e9ee5fb2688319077ec1/src/Foundation/Validation/GeneratedValidatorAttribute.cs)
- Inherits: `Attribute`

On an assembly that declares rules for a type of another assembly: the validator the generator wrote for them. The assemblies that reference this one run it with the type's other validators.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ContributedValidatorAttribute
    : System.Attribute
{
    // ...
}
```

## Constructors

- [ContributedValidatorAttribute(Type, Type)](/LaunchPad/api/rocket.surgery.launchpad.foundation/contributedvalidatorattribute/constructors.md#constructor-type-type) -- On an assembly that declares rules for a type of another assembly: the validator the generator wrote for them. The assemblies that reference this one run it with the type's other validators.

## Properties

- [Type](/LaunchPad/api/rocket.surgery.launchpad.foundation/contributedvalidatorattribute/properties.md#type) : `Type` `get` -- The type validated.
- [Validator](/LaunchPad/api/rocket.surgery.launchpad.foundation/contributedvalidatorattribute/properties.md#validator) : `Type` `get` -- The validator with the rules this assembly declares for it.
