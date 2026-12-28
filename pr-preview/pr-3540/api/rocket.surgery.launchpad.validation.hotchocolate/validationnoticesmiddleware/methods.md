# ValidationNoticesMiddleware Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationNoticesMiddleware](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware.md)
- Kind: `Methods`
- Members: `1`

Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values.

<a id="usevalidationnotices"></a>
<a id="usevalidationnotices-irequestexecutorbuilder"></a>

## UseValidationNotices(IRequestExecutorBuilder)

- Name: `UseValidationNotices(IRequestExecutorBuilder)`
- Modifiers: `extension`
- Returns: `IRequestExecutorBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3540-merge.Sha.9223b6b026533ca7cac7831d006f1031536c8b68/src/Validation.HotChocolate/Validation/ValidationNoticesMiddleware.cs#L28-L39)

Adds the middleware around the execution of the operation.

```csharp
public static class ValidationNoticesMiddleware
{
    public static IRequestExecutorBuilder UseValidationNotices(
        this IRequestExecutorBuilder builder)
    {
        // ...
    }
}
```

## Parameters

- `builder` (`IRequestExecutorBuilder`)
  The GraphQL builder.

## Returns

`IRequestExecutorBuilder` -- The GraphQL builder.
