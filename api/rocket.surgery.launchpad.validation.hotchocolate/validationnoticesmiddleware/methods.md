# ValidationNoticesMiddleware Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationNoticesMiddleware](/LaunchPad/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware.md)
- Kind: `Methods`
- Members: `1`

Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values.

<a id="usevalidationnotices"></a>
<a id="usevalidationnotices-irequestexecutorbuilder"></a>

## UseValidationNotices(IRequestExecutorBuilder)

- Name: `UseValidationNotices(IRequestExecutorBuilder)`
- Modifiers: `extension`
- Returns: `IRequestExecutorBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.329b42bc566d6b91c5f466080573b07b92c9aaa2/src/Validation.HotChocolate/Validation/ValidationNoticesMiddleware.cs#L28-L39)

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
