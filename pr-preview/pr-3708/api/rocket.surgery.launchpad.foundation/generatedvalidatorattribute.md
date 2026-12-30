# GeneratedValidatorAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1586`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3708-merge.Sha.36dddf034920cb443b84d1c6ee411d272e9d36e3/src/Foundation/Validation/GeneratedValidatorAttribute.cs)
- Inherits: `Attribute`

On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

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

- [GeneratedValidatorAttribute(Type)](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation/generatedvalidatorattribute/constructors.md#constructor-type) -- On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

## Properties

- [Type](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation/generatedvalidatorattribute/properties.md#type) : `Type` `get` -- The type validated.
