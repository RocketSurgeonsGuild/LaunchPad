# ValidationFailedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-beta.493`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/ValidationFailedException.cs)
- Inherits: `Exception`

A value did not meet its rules. It carries the result, which each transport answers in its own error shape: a 422 with problem details over HTTP, `InvalidArgument` over gRPC, one error for each failure in GraphQL.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed class ValidationFailedException
    : System.Exception
{
    // ...
}
```

## Constructors

- [ValidationFailedException](/LaunchPad/api/rocket.surgery.launchpad.validation/validationfailedexception/constructors.md#constructor) -- Creates the exception with no result.
- [ValidationFailedException(string)](/LaunchPad/api/rocket.surgery.launchpad.validation/validationfailedexception/constructors.md#constructor-string) -- Creates the exception with a message and no result.
- [ValidationFailedException(string, Exception)](/LaunchPad/api/rocket.surgery.launchpad.validation/validationfailedexception/constructors.md#constructor-string-exception) -- Creates the exception with a message and no result.
- [ValidationFailedException(ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.validation/validationfailedexception/constructors.md#constructor-validationresult) -- Creates the exception for a result that has errors.

## Properties

- [Result](/LaunchPad/api/rocket.surgery.launchpad.validation/validationfailedexception/properties.md#result) : [ValidationResult](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult.md) `get` -- The result of the validation: its errors, and the warnings and information that came with them.
