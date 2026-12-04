# ObjectValidator

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1336`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3386-merge.Sha.50c3295b144fdb13ae78e5e431dd3431c637845e/src/Validation/ObjectValidator.cs)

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

- [Type](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/properties.md#type) : `Type` `abstract` `get` -- The type validated.

## Methods

- [TryValidate(IServiceProvider, object, ValidationResult)](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/methods.md#tryvalidate-iserviceprovider-object-validationresult) : `bool` `abstract` -- Validates a value, if none of the type's rules waits.
- [TryValidateMember(IServiceProvider, object, string, ValidationResult)](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/methods.md#tryvalidatemember-iserviceprovider-object-string-validationresult) : `bool` `abstract` -- Validates one member of a value, if none of its rules waits.
- [ValidateAsync(IServiceProvider, object, CancellationToken)](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/methods.md#validateasync-iserviceprovider-object-cancellationtoken) : `ValueTask<ValidationResult>` `abstract` -- Validates a value.
- [ValidateMemberAsync(IServiceProvider, object, string, CancellationToken)](/LaunchPad/pr-preview/pr-3386/api/rocket.surgery.launchpad.validation/objectvalidator/methods.md#validatememberasync-iserviceprovider-object-string-cancellationtoken) : `ValueTask<ValidationResult>` `abstract` -- Validates one member of a value.
