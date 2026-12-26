# ValidationNoticesMiddleware

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Version: `2.0.1-pr.1428`
- Namespace: `Rocket.Surgery.LaunchPad.HotChocolate.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3527-merge.Sha.82ef412db22c5c1a4bc2f3df1901856eb3e5ba2c/src/Validation.HotChocolate/Validation/ValidationNoticesMiddleware.cs)

Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.HotChocolate.Validation;

public static class ValidationNoticesMiddleware
{
    // ...
}
```

## Methods

- [UseValidationNotices(IRequestExecutorBuilder)](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/methods.md#usevalidationnotices-irequestexecutorbuilder) : `IRequestExecutorBuilder` `extension` -- Adds the middleware around the execution of the operation.

## Fields

- [ExtensionName](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) : `string` `static` -- The extension of a result the notices are sent in.
