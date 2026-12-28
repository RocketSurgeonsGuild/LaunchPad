# ValidationFailedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1440`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3519-merge.Sha.dc30c5060cadc2f1084c66cf01cba0dcfe9eb174/src/Foundation/Validation/ValidationFailedException.cs)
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

- [ValidationFailedException](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.foundation/validationfailedexception/constructors.md#constructor) -- Creates the exception with no result.
- [ValidationFailedException(string)](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.foundation/validationfailedexception/constructors.md#constructor-string) -- Creates the exception with a message and no result.
- [ValidationFailedException(string, Exception)](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.foundation/validationfailedexception/constructors.md#constructor-string-exception) -- Creates the exception with a message and no result.
- [ValidationFailedException(ValidationResult)](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.foundation/validationfailedexception/constructors.md#constructor-validationresult) -- Creates the exception for a result that has errors.

## Properties

- [Result](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.foundation/validationfailedexception/properties.md#result) : [ValidationResult](/LaunchPad/pr-preview/pr-3519/api/rocket.surgery.launchpad.foundation/validationresult.md) `get` -- The result of the validation: its errors, and the warnings and information that came with them.
