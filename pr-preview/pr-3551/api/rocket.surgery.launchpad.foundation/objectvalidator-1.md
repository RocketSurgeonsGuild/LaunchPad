# ObjectValidator<T>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1461`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.a60b15988451e168c2f58fe8f0541d65e1617c8d/src/Foundation/Validation/ObjectValidator.cs)
- Inherits: [ObjectValidator](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/objectvalidator.md)

The [ObjectValidator](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/objectvalidator.md) of a `T`: it asks the services for the type's `Validation.IValidator`1` and `Validation.IValidateMembers`1`.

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

- [ObjectValidator](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/objectvalidator-1/constructors.md#constructor)

## Properties

- [Type](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/objectvalidator-1/properties.md#type) : `Type` `get` -- The type validated.

## Methods

- [TryValidateMember(IServiceProvider, object, string, ValidationResult)](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/objectvalidator-1/methods.md#tryvalidatemember-iserviceprovider-object-string-validationresult) : `bool` -- Validates one member of a value, if none of its rules waits.
- [ValidateAsync(IServiceProvider, object, CancellationToken)](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/objectvalidator-1/methods.md#validateasync-iserviceprovider-object-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates a value.
- [ValidateMemberAsync(IServiceProvider, object, string, CancellationToken)](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.foundation/objectvalidator-1/methods.md#validatememberasync-iserviceprovider-object-string-cancellationtoken) : `ValueTask<ValidationResult>` -- Validates one member of a value.
