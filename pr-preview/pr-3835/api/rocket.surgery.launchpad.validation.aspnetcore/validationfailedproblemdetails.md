# ValidationFailedProblemDetails

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3835-merge.Sha.afdea995bfa47550e44fe847a05862ce341c3465/foundation/src/Validation.AspNetCore/ValidationFailedProblemDetails.cs)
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

- [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/constructors.md#constructor)

## Properties

- [Errors](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/properties.md#errors) : `IReadOnlyDictionary<string, ValidationError[]>` `get; init` -- The errors, by the path of the member each is about (empty for the request as a whole): the same as in the `Foundation.UnprocessableEntity` case of a response.

## Methods

- [From(ValidationFailedException)](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/methods.md#from-validationfailedexception) : [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) `static` -- Creates the problem details for the result of a `Validation.ValidationFailedException`.
- [From(ValidationResult)](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/methods.md#from-validationresult) : [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) `static` -- Creates the problem details for a result.
