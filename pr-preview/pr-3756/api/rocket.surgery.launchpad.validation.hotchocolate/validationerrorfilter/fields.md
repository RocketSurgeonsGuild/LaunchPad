# ValidationErrorFilter Fields

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter.md)
- Kind: `Fields`
- Members: `1`

Reports a request LaunchPad's validators rejected as the generated fields report the `Foundation.UnprocessableEntity` case of a union: one `BAD_USER_INPUT` error with the name of the case in `extensions.case` and every failure in `extensions.errors`, by the path of its member. The warnings and information that came with the errors go to the `Validation.ValidationNotices`.

<a id="errorcode"></a>

## ErrorCode

- Name: `ErrorCode`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/hotchocolate/src/Validation.HotChocolate/ValidationErrorFilter.cs)

The error code of a rejected request.

```csharp
public const static string ErrorCode
```
