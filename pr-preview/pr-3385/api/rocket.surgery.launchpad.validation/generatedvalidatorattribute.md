# GeneratedValidatorAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1334`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/GeneratedValidatorAttribute.cs)
- Inherits: `Attribute`

On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class GeneratedValidatorAttribute
    : System.Attribute
{
    // ...
}
```

## Constructors

- [GeneratedValidatorAttribute(Type)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/generatedvalidatorattribute/constructors.md#constructor-type) -- On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

## Properties

- [Type](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/generatedvalidatorattribute/properties.md#type) : `Type` `get` -- The type validated.
