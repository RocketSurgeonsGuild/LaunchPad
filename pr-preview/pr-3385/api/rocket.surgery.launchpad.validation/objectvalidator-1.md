# ObjectValidator<T>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1334`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/ObjectValidator.cs)
- Inherits: [ObjectValidator](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator.md)

The [ObjectValidator](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator.md) of a `T`: it asks the services for the type's `Validation.IValidateAsync`1` and `Validation.IValidateMembers`1`.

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

- [ObjectValidator](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator-1/constructors.md#constructor)

## Properties

- [Type](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator-1/properties.md#type) : `Type` `get` -- The type validated.

## Methods

- [TryValidate(IServiceProvider, object, ValidationResult)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator-1/methods.md#tryvalidate-iserviceprovider-object-validationresult) : `bool` -- Validates a value, if none of the type's rules waits.
- [TryValidateMember(IServiceProvider, object, string, ValidationResult)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator-1/methods.md#tryvalidatemember-iserviceprovider-object-string-validationresult) : `bool` -- Validates one member of a value, if none of its rules waits.
- [ValidateAsync(IServiceProvider, object, CancellationToken)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator-1/methods.md#validateasync-iserviceprovider-object-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates a value.
- [ValidateMemberAsync(IServiceProvider, object, string, CancellationToken)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/objectvalidator-1/methods.md#validatememberasync-iserviceprovider-object-string-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates one member of a value.
