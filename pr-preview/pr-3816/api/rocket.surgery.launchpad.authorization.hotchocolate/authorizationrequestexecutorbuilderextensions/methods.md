# AuthorizationRequestExecutorBuilderExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Type: [AuthorizationRequestExecutorBuilderExtensions](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationrequestexecutorbuilderextensions.md)
- Kind: `Methods`
- Members: `1`

Hands the caller of a GraphQL operation to its fields.

<a id="useoperationcaller"></a>
<a id="useoperationcaller-irequestexecutorbuilder"></a>

## UseOperationCaller(IRequestExecutorBuilder)

- Name: `UseOperationCaller(IRequestExecutorBuilder)`
- Modifiers: `extension`
- Returns: `IRequestExecutorBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3816-merge.Sha.a495d1c17580ed2c3822ea7e76e2e343c0d0ee47/hotchocolate/src/Authorization.HotChocolate/AuthorizationRequestExecutorBuilderExtensions.cs#L28-L37)

Sends the requests of each operation as its caller, also those of an operation over a WebSocket and of a subscription's events. The package's joint calls it for the application's default schema. An application calls it for each other schema it has.

```csharp
public static class AuthorizationRequestExecutorBuilderExtensions
{
    public static IRequestExecutorBuilder UseOperationCaller(
        this IRequestExecutorBuilder builder)
    {
        // ...
    }
}
```

## Parameters

- `builder` (`IRequestExecutorBuilder`)
  The builder of the schema.

## Returns

`IRequestExecutorBuilder` -- The builder.

## Remarks

Without it, a field has a caller only where Hot Chocolate runs the operation in a service scope that has one, such as that of an HTTP request.
