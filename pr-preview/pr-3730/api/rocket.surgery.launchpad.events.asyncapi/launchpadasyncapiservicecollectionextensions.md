# LaunchPadAsyncApiServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.asyncapi.md)
- Version: `2.0.1-pr.1760`
- Namespace: `Rocket.Surgery.LaunchPad.Events.AsyncApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3730-merge.Sha.7a6c757b4eaeae18096e9a0a35d2b7a6ec1a9982/eventing/src/Events.AsyncApi/LaunchPadAsyncApiServiceCollectionExtensions.cs)

Registers the AsyncAPI documents of an application's event hosts.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.AsyncApi;

public static class LaunchPadAsyncApiServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddLaunchPadAsyncApi(IServiceCollection)](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.asyncapi/launchpadasyncapiservicecollectionextensions/methods.md#addlaunchpadasyncapi-iservicecollection) : `IServiceCollection` `extension` -- Adds an AsyncAPI document for each audience and version of the events the registered event hosts list, and tells the Scalar viewer about each. [AsyncApiJoint](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint.md) calls it; an application without Joints calls it after its hosts' `Add{Host}()`, and maps the documents with `app.MapAsyncApi()`.
