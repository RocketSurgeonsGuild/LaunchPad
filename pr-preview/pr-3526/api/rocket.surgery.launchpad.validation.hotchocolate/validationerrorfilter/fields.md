# ValidationErrorFilter Fields

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3526/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3526/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter.md)
- Kind: `Fields`
- Members: `1`

Reports each failure of a request LaunchPad's validators rejected as a `VALIDATION` error, with the path of the member, the rule's code, its severity and the values of the message's placeholders as extensions. The warnings and information that came with the errors are reported the same way, with their own severity.

<a id="validationcode"></a>

## ValidationCode

- Name: `ValidationCode`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3526-merge.Sha.3392596833d9fc10b62c9c9a38b3437138234bbf/src/Validation.HotChocolate/Validation/ValidationErrorFilter.cs)

The error code of a validation failure.

```csharp
public const static string ValidationCode
```
