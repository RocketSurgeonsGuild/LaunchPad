# LaunchPadAsyncApiServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/api/rocket.surgery.launchpad.events.asyncapi.md)
- Version: `2.0.1-beta.755`
- Namespace: `Rocket.Surgery.LaunchPad.Events.AsyncApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/eventing/src/Events.AsyncApi/LaunchPadAsyncApiServiceCollectionExtensions.cs)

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

- [AddLaunchPadAsyncApi(IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.events.asyncapi/launchpadasyncapiservicecollectionextensions/methods.md#addlaunchpadasyncapi-iservicecollection) : `IServiceCollection` `extension` -- Adds an AsyncAPI document for each audience and version of the events the registered event hosts list, and tells the Scalar viewer about each. [AsyncApiJoint](/LaunchPad/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint.md) calls it; an application without Joints calls it after its hosts' `Add{Host}()`, and maps the documents with `app.MapAsyncApi()`.
