# AuthorizationRequestExecutorBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Version: `2.0.1-pr.1760`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.HotChocolate`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3730-merge.Sha.7a6c757b4eaeae18096e9a0a35d2b7a6ec1a9982/hotchocolate/src/Authorization.HotChocolate/AuthorizationRequestExecutorBuilderExtensions.cs)

Hands the caller of a GraphQL operation to its fields.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization.HotChocolate;

public static class AuthorizationRequestExecutorBuilderExtensions
{
    // ...
}
```

## Methods

- [UseOperationCaller(IRequestExecutorBuilder)](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationrequestexecutorbuilderextensions/methods.md#useoperationcaller-irequestexecutorbuilder) : `IRequestExecutorBuilder` `extension` -- Sends the requests of each operation as its caller, also those of an operation over a WebSocket and of a subscription's events. The package's joint calls it for the application's default schema. An application calls it for each other schema it has.
