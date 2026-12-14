# ValidationErrorFilter

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3426/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Version: `2.0.1-pr.1374`
- Namespace: `Rocket.Surgery.LaunchPad.HotChocolate.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3426-merge.Sha.a99b54b5317dd89aab7cc7a24baf78259f6756da/src/Validation.HotChocolate/Validation/ValidationErrorFilter.cs)
- Implements: `IErrorFilter`

Reports each failure of a request LaunchPad's validators rejected as a `VALIDATION` error, with the path of the member, the rule's code, its severity and the values of the message's placeholders as extensions. The warnings and information that came with the errors are reported the same way, with their own severity.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.HotChocolate.Validation;

public sealed class ValidationErrorFilter
    : HotChocolate.Execution.IErrorFilter
{
    // ...
}
```

## Constructors

- [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3426/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/constructors.md#constructor)

## Methods

- [OnError(IError)](/LaunchPad/pr-preview/pr-3426/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/methods.md#onerror-ierror) : `IError` -- OnError is called whenever an error occurred during execution of a query.

## Fields

- [ValidationCode](/LaunchPad/pr-preview/pr-3426/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/fields.md#validationcode) : `string` `static` -- The error code of a validation failure.
