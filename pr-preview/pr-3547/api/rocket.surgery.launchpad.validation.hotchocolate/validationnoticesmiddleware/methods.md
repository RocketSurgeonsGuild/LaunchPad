# ValidationNoticesMiddleware Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationNoticesMiddleware](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware.md)
- Kind: `Methods`
- Members: `1`

Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3547/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values.

<a id="usevalidationnotices"></a>
<a id="usevalidationnotices-irequestexecutorbuilder"></a>

## UseValidationNotices(IRequestExecutorBuilder)

- Name: `UseValidationNotices(IRequestExecutorBuilder)`
- Modifiers: `extension`
- Returns: `IRequestExecutorBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3547-merge.Sha.87c4771f428b07f92dfc6091c3ef96dcd5743924/src/Validation.HotChocolate/Validation/ValidationNoticesMiddleware.cs#L28-L39)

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
