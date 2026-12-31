# LaunchPadAsyncApiServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.asyncapi.md)
- Version: `2.0.1-pr.1697`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3747-merge.Sha.4f280792f64bbc6e9004be5d37f1a901533d8404/eventing/src/AsyncApi/LaunchPadAsyncApiServiceCollectionExtensions.cs)

Registers the AsyncAPI documents of an application's event hosts.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

public static class LaunchPadAsyncApiServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddLaunchPadAsyncApi(IServiceCollection)](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.asyncapi/launchpadasyncapiservicecollectionextensions/methods.md#addlaunchpadasyncapi-iservicecollection) : `IServiceCollection` `extension` -- Adds an AsyncAPI document for each audience and version of the events the registered event hosts list, and tells the Scalar viewer about each. [AsyncApiJoint](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.asyncapi/asyncapijoint.md) calls it; an application without Joints calls it after its hosts' `Add{Host}()`, and maps the documents with `app.MapAsyncApi()`.
