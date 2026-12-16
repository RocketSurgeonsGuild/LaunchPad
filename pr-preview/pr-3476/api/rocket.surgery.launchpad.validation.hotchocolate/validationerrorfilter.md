# ValidationErrorFilter

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3476/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Version: `2.0.1-pr.1391`
- Namespace: `Rocket.Surgery.LaunchPad.HotChocolate.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3476-merge.Sha.2e18b8d69bcf6c025322645afa3a31de83af663c/src/Validation.HotChocolate/Validation/ValidationErrorFilter.cs)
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

- [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3476/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/constructors.md#constructor)

## Methods

- [OnError(IError)](/LaunchPad/pr-preview/pr-3476/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/methods.md#onerror-ierror) : `IError` -- OnError is called whenever an error occurred during execution of a query.

## Fields

- [ValidationCode](/LaunchPad/pr-preview/pr-3476/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter/fields.md#validationcode) : `string` `static` -- The error code of a validation failure.
