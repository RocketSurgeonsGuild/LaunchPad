# ValidatorAssemblyAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatorAssemblyAttribute](/LaunchPad/pr-preview/pr-3421/api/rocket.surgery.launchpad.foundation/validatorassemblyattribute.md)
- Kind: `Constructors`
- Members: `1`

On an assembly the generator wrote validators into: the class that registers them, which the assemblies that reference this one call.

<a id="constructor"></a>
<a id="constructor-type-string"></a>

## ValidatorAssemblyAttribute(Type, string)

- Name: `Constructor(Type, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3421-merge.Sha.05e74428d43416e86a99d66983e2869b30f5d596/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L69-L79)

On an assembly the generator wrote validators into: the class that registers them, which the assemblies that reference this one call.

```csharp
public sealed class ValidatorAssemblyAttribute
{
    public ValidatorAssemblyAttribute(
        Type registration,
        string method)
    {
        // ...
    }
}
```

## Parameters

- `registration` (`Type`)
  The class with the method that registers the assembly's validators.
- `method` (`string`)
  The method's name.
