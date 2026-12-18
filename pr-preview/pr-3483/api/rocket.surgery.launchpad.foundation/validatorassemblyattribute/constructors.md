# ValidatorAssemblyAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3483/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatorAssemblyAttribute](/LaunchPad/pr-preview/pr-3483/api/rocket.surgery.launchpad.foundation/validatorassemblyattribute.md)
- Kind: `Constructors`
- Members: `1`

On an assembly the generator wrote validators into: the class that registers them, which the assemblies that reference this one call.

<a id="constructor"></a>
<a id="constructor-type-string"></a>

## ValidatorAssemblyAttribute(Type, string)

- Name: `Constructor(Type, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3483-merge.Sha.47788e1dc7f9c4affb3c5e09fdfa182aa9fa2d70/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L69-L79)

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
