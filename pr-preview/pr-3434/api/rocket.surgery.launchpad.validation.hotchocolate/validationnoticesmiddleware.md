# ValidationNoticesMiddleware

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3434/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Version: `2.0.1-pr.1366`
- Namespace: `Rocket.Surgery.LaunchPad.HotChocolate.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3434-merge.Sha.d22b06f43f32d16c2ab5b4eb69302b01310e058e/src/Validation.HotChocolate/Validation/ValidationNoticesMiddleware.cs)

Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3434/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.HotChocolate.Validation;

public static class ValidationNoticesMiddleware
{
    // ...
}
```

## Methods

- [UseValidationNotices(IRequestExecutorBuilder)](/LaunchPad/pr-preview/pr-3434/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/methods.md#usevalidationnotices-irequestexecutorbuilder) : `IRequestExecutorBuilder` `extension` -- Adds the middleware around the execution of the operation.

## Fields

- [ExtensionName](/LaunchPad/pr-preview/pr-3434/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) : `string` `static` -- The extension of a result the notices are sent in.
