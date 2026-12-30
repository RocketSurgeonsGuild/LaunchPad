# ValidationFailedException

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1784`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/foundation/src/Foundation/Validation/ValidationFailedException.cs)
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

- [ValidationFailedException](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationfailedexception/constructors.md#constructor) -- Creates the exception with no result.
- [ValidationFailedException(string)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationfailedexception/constructors.md#constructor-string) -- Creates the exception with a message and no result.
- [ValidationFailedException(string, Exception)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationfailedexception/constructors.md#constructor-string-exception) -- Creates the exception with a message and no result.
- [ValidationFailedException(ValidationResult)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationfailedexception/constructors.md#constructor-validationresult) -- Creates the exception for a result that has errors.

## Properties

- [Result](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationfailedexception/properties.md#result) : [ValidationResult](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationresult.md) `get` -- The result of the validation: its errors, and the warnings and information that came with them.
