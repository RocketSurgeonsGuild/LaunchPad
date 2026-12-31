# LaunchPadAsyncApiServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.asyncapi.md)
- Version: `2.0.1-pr.1577`
- Namespace: `Rocket.Surgery.LaunchPad.Events.AsyncApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/eventing/src/Events.AsyncApi/LaunchPadAsyncApiServiceCollectionExtensions.cs)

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

- [AddLaunchPadAsyncApi(IServiceCollection)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.asyncapi/launchpadasyncapiservicecollectionextensions/methods.md#addlaunchpadasyncapi-iservicecollection) : `IServiceCollection` `extension` -- Adds an AsyncAPI document for each audience and version of the events the registered event hosts list, and tells the Scalar viewer about each. [AsyncApiJoint](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint.md) calls it; an application without Joints calls it after its hosts' `Add{Host}()`, and maps the documents with `app.MapAsyncApi()`.
