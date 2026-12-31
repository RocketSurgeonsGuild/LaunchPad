# ObjectValidator

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3817-merge.Sha.e526c222144fe421a3d44e3dd280067deae6d215/foundation/src/Foundation/Validation/ObjectValidator.cs)

Validates a value whose type is known only at run time, with the validator registered for that type: what a form component has when all it is given is the model. The registration the generator writes adds one for every validated type, so finding it takes no reflection.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public abstract class ObjectValidator
{
    // ...
}
```

## Properties

- [Type](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.foundation/objectvalidator/properties.md#type) : `Type` `abstract` `get` -- The type validated.

## Methods

- [Fields(IServiceProvider, object)](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.foundation/objectvalidator/methods.md#fields-iserviceprovider-object) : [ValidatedFields](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.foundation/validatedfields.md) -- The fields of a value and of the objects in it.
- [TryValidateMember(IServiceProvider, object, string, ValidationResult)](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.foundation/objectvalidator/methods.md#tryvalidatemember-iserviceprovider-object-string-validationresult) : `bool` `abstract` -- Validates one member of a value, if none of its rules waits.
- [ValidateAsync(IServiceProvider, object, CancellationToken)](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.foundation/objectvalidator/methods.md#validateasync-iserviceprovider-object-cancellationtoken) : `ValueTask<ValidationResult>` `abstract` -- Validates a value.
- [ValidateMemberAsync(IServiceProvider, object, string, CancellationToken)](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.foundation/objectvalidator/methods.md#validatememberasync-iserviceprovider-object-string-cancellationtoken) : `ValueTask<ValidationResult>` `abstract` -- Validates one member of a value.
