# ValidationFailedProblemDetails

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Version: `2.0.1-beta.747`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.8f6d9dd263a51acbd611c09d713c9e23dd4ea0f2/foundation/src/Validation.AspNetCore/ValidationFailedProblemDetails.cs)
- Inherits: `ProblemDetails`

The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about. The warnings and information that came with them are `Validation.ValidationNotices`, which travel in a header of the response.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.AspNetCore;

public sealed class ValidationFailedProblemDetails
    : Microsoft.AspNetCore.Mvc.ProblemDetails
{
    // ...
}
```

## Constructors

- [ValidationFailedProblemDetails](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/constructors.md#constructor)

## Properties

- [Errors](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/properties.md#errors) : `IReadOnlyDictionary<string, ValidationError[]>` `get; init` -- The errors, by the path of the member each is about (empty for the request as a whole): the same as in the `Foundation.UnprocessableEntity` case of a response.

## Methods

- [From(ValidationFailedException)](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/methods.md#from-validationfailedexception) : [ValidationFailedProblemDetails](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) `static` -- Creates the problem details for the result of a `Validation.ValidationFailedException`.
- [From(ValidationResult)](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/methods.md#from-validationresult) : [ValidationFailedProblemDetails](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) `static` -- Creates the problem details for a result.
