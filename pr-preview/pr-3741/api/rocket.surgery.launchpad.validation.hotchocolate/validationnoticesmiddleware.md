# ValidationNoticesMiddleware

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.HotChocolate`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.f6a0ddecaee78f6f48d5d3d98c410a19e34795f8/hotchocolate/src/Validation.HotChocolate/ValidationNoticesMiddleware.cs)

Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values. A batch of variables has the notices of all its sets in its first result. The parts of a deferred result and the events of a subscription have none.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.HotChocolate;

public static class ValidationNoticesMiddleware
{
    // ...
}
```

## Methods

- [UseValidationNotices(IRequestExecutorBuilder)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/methods.md#usevalidationnotices-irequestexecutorbuilder) : `IRequestExecutorBuilder` `extension` -- Adds the middleware around the execution of the operation.

## Fields

- [ExtensionName](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) : `string` `static` -- The extension of a result the notices are sent in.
