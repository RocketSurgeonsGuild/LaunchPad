# GeneratedValidatorAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation.md)
- Type: [GeneratedValidatorAttribute](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation/generatedvalidatorattribute.md)
- Kind: `Constructors`
- Members: `1`

On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

<a id="constructor"></a>
<a id="constructor-type"></a>

## GeneratedValidatorAttribute(Type)

- Name: `Constructor(Type)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3696-merge.Sha.0a772f34bd8d54c365a1df7ca4694fc95e08d56b/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L13-L18)

On a validator the generator wrote: the type it validates. With the [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md) of its rule methods it is the rule manifest, which the generator reads from referenced assemblies in place of their source.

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
