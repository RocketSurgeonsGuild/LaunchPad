# ValidationErrorFilter

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3481/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Version: `2.0.1-pr.1399`
- Namespace: `Rocket.Surgery.LaunchPad.HotChocolate.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3481-merge.Sha.0f44bd890e01042d24eb100d6f32e856fd90d584/src/Validation.HotChocolate/Validation/ValidationErrorFilter.cs)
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

- [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3481/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/constructors.md#constructor)

## Methods

- [OnError(IError)](/LaunchPad/pr-preview/pr-3481/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/methods.md#onerror-ierror) : `IError` -- OnError is called whenever an error occurred during execution of a query.

## Fields

- [ValidationCode](/LaunchPad/pr-preview/pr-3481/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/fields.md#validationcode) : `string` `static` -- The error code of a validation failure.
