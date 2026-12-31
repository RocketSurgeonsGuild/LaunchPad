# ValidationNoticesMiddleware Fields

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationNoticesMiddleware](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware.md)
- Kind: `Fields`
- Members: `1`

Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values. A batch of variables has the notices of all its sets in its first result. The parts of a deferred result and the events of a subscription have none.

<a id="extensionname"></a>

## ExtensionName

- Name: `ExtensionName`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/hotchocolate/src/Validation.HotChocolate/ValidationNoticesMiddleware.cs)

The extension of a result the notices are sent in.

```csharp
public const static string ExtensionName
```
