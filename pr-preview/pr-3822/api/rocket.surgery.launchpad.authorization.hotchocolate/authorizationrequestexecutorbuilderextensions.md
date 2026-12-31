# AuthorizationRequestExecutorBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Version: `2.0.1-pr.1551`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.HotChocolate`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/hotchocolate/src/Authorization.HotChocolate/AuthorizationRequestExecutorBuilderExtensions.cs)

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

- [UseOperationCaller(IRequestExecutorBuilder)](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationrequestexecutorbuilderextensions/methods.md#useoperationcaller-irequestexecutorbuilder) : `IRequestExecutorBuilder` `extension` -- Sends the requests of each operation as its caller, also those of an operation over a WebSocket and of a subscription's events. The package's joint calls it for the application's default schema. An application calls it for each other schema it has.
