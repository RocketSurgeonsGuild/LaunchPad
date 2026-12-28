# ContributedValidatorAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3535/api/rocket.surgery.launchpad.foundation.md)
- Type: [ContributedValidatorAttribute](/LaunchPad/pr-preview/pr-3535/api/rocket.surgery.launchpad.foundation/contributedvalidatorattribute.md)
- Kind: `Constructors`
- Members: `1`

On an assembly that declares rules for a type of another assembly: the validator the generator wrote for them. The assemblies that reference this one run it with the type's other validators.

<a id="constructor"></a>
<a id="constructor-type-type"></a>

## ContributedValidatorAttribute(Type, Type)

- Name: `Constructor(Type, Type)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3535-merge.Sha.bab81c7c13be83c65b8ccb62f61256f7dd81dd02/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L91-L101)

On an assembly that declares rules for a type of another assembly: the validator the generator wrote for them. The assemblies that reference this one run it with the type's other validators.

```csharp
public sealed class ContributedValidatorAttribute
{
    public ContributedValidatorAttribute(
        Type type,
        Type validator)
    {
        // ...
    }
}
```

## Parameters

- `type` (`Type`)
  The type validated.
- `validator` (`Type`)
  The validator with the rules this assembly declares for it.
