# ValidatorAssemblyAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidatorAssemblyAttribute](/LaunchPad/api/rocket.surgery.launchpad.validation/validatorassemblyattribute.md)
- Kind: `Constructors`
- Members: `1`

On an assembly the generator wrote validators into: the class that registers them, which the assemblies that reference this one call.

<a id="constructor"></a>
<a id="constructor-type-string"></a>

## ValidatorAssemblyAttribute(Type, string)

- Name: `Constructor(Type, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/GeneratedValidatorAttribute.cs#L69-L79)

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
