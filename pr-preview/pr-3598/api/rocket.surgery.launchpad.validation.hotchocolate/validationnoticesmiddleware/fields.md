# ValidationNoticesMiddleware Fields

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationNoticesMiddleware](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware.md)
- Kind: `Fields`
- Members: `1`

Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values.

<a id="extensionname"></a>

## ExtensionName

- Name: `ExtensionName`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3598-merge.Sha.d8bcf71f9ba5d863bdc9550d5a2cfd4c59d8694d/src/Validation.HotChocolate/Validation/ValidationNoticesMiddleware.cs)

The extension of a result the notices are sent in.

```csharp
public const static string ExtensionName
```
