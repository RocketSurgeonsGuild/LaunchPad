# ObjectValidator<T>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-beta.493`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/ObjectValidator.cs)
- Inherits: [ObjectValidator](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator.md)

The [ObjectValidator](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator.md) of a `T`: it asks the services for the type's `Validation.IValidator`1` and `Validation.IValidateMembers`1`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ObjectValidator<T>
    : Rocket.Surgery.LaunchPad.Validation.ObjectValidator
{
    // ...
}
```

## Type Parameters

- `T` -- The type validated.

## Constructors

- [ObjectValidator](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator-1/constructors.md#constructor)

## Properties

- [Type](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator-1/properties.md#type) : `Type` `get` -- The type validated.

## Methods

- [TryValidateMember(IServiceProvider, object, string, ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator-1/methods.md#tryvalidatemember-iserviceprovider-object-string-validationresult) : `bool` -- Validates one member of a value, if none of its rules waits.
- [ValidateAsync(IServiceProvider, object, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator-1/methods.md#validateasync-iserviceprovider-object-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates a value.
- [ValidateMemberAsync(IServiceProvider, object, string, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.validation/objectvalidator-1/methods.md#validatememberasync-iserviceprovider-object-string-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates one member of a value.
