# AuthorizationRequestExecutorBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.HotChocolate`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3794-merge.Sha.62692baa2ca1ec8fe8c93736580a3c230de85c0a/hotchocolate/src/Authorization.HotChocolate/AuthorizationRequestExecutorBuilderExtensions.cs)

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

- [UseOperationCaller(IRequestExecutorBuilder)](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationrequestexecutorbuilderextensions/methods.md#useoperationcaller-irequestexecutorbuilder) : `IRequestExecutorBuilder` `extension` -- Sends the requests of each operation as its caller, also those of an operation over a WebSocket and of a subscription's events. The package's joint calls it for the application's default schema. An application calls it for each other schema it has.
