# ValidationNoticesMiddleware Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationNoticesMiddleware](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware.md)
- Kind: `Methods`
- Members: `1`

Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values. A batch of variables has the notices of all its sets in its first result. The parts of a deferred result and the events of a subscription have none.

<a id="usevalidationnotices"></a>
<a id="usevalidationnotices-irequestexecutorbuilder"></a>

## UseValidationNotices(IRequestExecutorBuilder)

- Name: `UseValidationNotices(IRequestExecutorBuilder)`
- Modifiers: `extension`
- Returns: `IRequestExecutorBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/hotchocolate/src/Validation.HotChocolate/ValidationNoticesMiddleware.cs#L29-L48)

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
