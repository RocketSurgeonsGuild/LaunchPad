# ValidationErrorFilter Fields

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter.md)
- Kind: `Fields`
- Members: `1`

Reports each failure of a request LaunchPad's validators rejected as a `VALIDATION` error, with the path of the member, the rule's code, its severity and the values of the message's placeholders as extensions. The warnings and information that came with the errors are reported the same way, with their own severity.

<a id="validationcode"></a>

## ValidationCode

- Name: `ValidationCode`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3597-merge.Sha.1c6eabbafdb77a6aa652d5894e68fda736509b57/src/Validation.HotChocolate/Validation/ValidationErrorFilter.cs)

The error code of a validation failure.

```csharp
public const static string ValidationCode
```
