# GeneratedValidatorAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation.md)
- Type: [GeneratedValidatorAttribute](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/generatedvalidatorattribute.md)
- Kind: `Constructors`
- Members: `1`

On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

<a id="constructor"></a>
<a id="constructor-type"></a>

## GeneratedValidatorAttribute(Type)

- Name: `Constructor(Type)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L13-L18)

On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

```csharp
public sealed class GeneratedValidatorAttribute
{
    public GeneratedValidatorAttribute(
        Type type)
    {
        // ...
    }
}
```

## Parameters

- `type` (`Type`)
  The type validated.
