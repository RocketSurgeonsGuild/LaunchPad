# ValidationErrorFilter

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Version: `2.0.1-pr.1696`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.HotChocolate`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.e5783604320422aeda43c28a134365191ac04a5b/hotchocolate/src/Validation.HotChocolate/ValidationErrorFilter.cs)
- Implements: `IErrorFilter`

Reports a request LaunchPad's validators rejected as the generated fields report the `Foundation.UnprocessableEntity` case of a union: one `BAD_USER_INPUT` error with the name of the case in `extensions.case` and every failure in `extensions.errors`, by the path of its member. The warnings and information that came with the errors go to the `Validation.ValidationNotices`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.HotChocolate;

public sealed class ValidationErrorFilter
    : HotChocolate.Execution.IErrorFilter
{
    // ...
}
```

## Constructors

- [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/constructors.md#constructor)

## Methods

- [OnError(IError)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/methods.md#onerror-ierror) : `IError` -- OnError is called whenever an error occurred during execution of a query.

## Fields

- [ErrorCode](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/fields.md#errorcode) : `string` `static` -- The error code of a rejected request.
