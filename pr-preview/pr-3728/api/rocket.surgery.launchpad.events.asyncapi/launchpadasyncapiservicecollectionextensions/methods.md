# LaunchPadAsyncApiServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.events.asyncapi.md)
- Type: [LaunchPadAsyncApiServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.events.asyncapi/launchpadasyncapiservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers the AsyncAPI documents of an application's event hosts.

<a id="addlaunchpadasyncapi"></a>
<a id="addlaunchpadasyncapi-iservicecollection"></a>

## AddLaunchPadAsyncApi(IServiceCollection)

- Name: `AddLaunchPadAsyncApi(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3728-merge.Sha.d40025fabd5301ae769ae9dfe277ffd93fba6b0f/eventing/src/Events.AsyncApi/LaunchPadAsyncApiServiceCollectionExtensions.cs#L32-L52)

Adds an AsyncAPI document for each audience and version of the events the registered event hosts list, and tells the Scalar viewer about each. [AsyncApiJoint](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint.md) calls it; an application without Joints calls it after its hosts' `Add{Host}()`, and maps the documents with `app.MapAsyncApi()`.

```csharp
public static class LaunchPadAsyncApiServiceCollectionExtensions
{
    public static IServiceCollection AddLaunchPadAsyncApi(
        this IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.

## Returns

`IServiceCollection` -- The service collection.

## Remarks

A document the application added already with `AddAsyncApi(name)` gets the events of that name too. Settings of a document (its title, its servers) are the application's: `services.Configure<AsyncApiOptions>("internal", ...)`.

Calling it again adds only the documents of the hosts registered since.
