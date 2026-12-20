# ContributedValidatorAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1414`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3497-merge.Sha.9040f9f34250409003b651bd6b18761ef627b0d9/src/Foundation/Validation/GeneratedValidatorAttribute.cs)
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

- [ContributedValidatorAttribute(Type, Type)](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation/contributedvalidatorattribute/constructors.md#constructor-type-type) -- On an assembly that declares rules for a type of another assembly: the validator the generator wrote for them. The assemblies that reference this one run it with the type's other validators.

## Properties

- [Type](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation/contributedvalidatorattribute/properties.md#type) : `Type` `get` -- The type validated.
- [Validator](/LaunchPad/pr-preview/pr-3497/api/rocket.surgery.launchpad.foundation/contributedvalidatorattribute/properties.md#validator) : `Type` `get` -- The validator with the rules this assembly declares for it.
