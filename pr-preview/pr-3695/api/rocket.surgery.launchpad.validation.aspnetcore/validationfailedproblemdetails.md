# ValidationFailedProblemDetails

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Version: `2.0.1-pr.1496`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3695-merge.Sha.6689e3fcbca95ec7f9d08516a79d0a72d079dd71/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)
- Inherits: `ProblemDetails`

The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about, and the warnings and information that came with them.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Validation;

public class ValidationFailedProblemDetails
    : Microsoft.AspNetCore.Mvc.ProblemDetails
{
    // ...
}
```

## Constructors

- [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/constructors.md#constructor)

## Properties

- [Errors](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/properties.md#errors) : `IDictionary<string, ValidationFailureDetail[]>` `get; init` -- The errors, by the path of the member each is about (empty for the request as a whole).
- [Notices](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/properties.md#notices) : `ValidationFailureDetail[]` `get; init` -- The warnings and the information: what the validators had to say that did not reject the request.

## Methods

- [From(ValidationFailedException)](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/methods.md#from-validationfailedexception) : [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) `static` -- Creates the problem details for the result of a `Validation.ValidationFailedException`.
- [From(ValidationResult)](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails/methods.md#from-validationresult) : [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) `static` -- Creates the problem details for a result.
