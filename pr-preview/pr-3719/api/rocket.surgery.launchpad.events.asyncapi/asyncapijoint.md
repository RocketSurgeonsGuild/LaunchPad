# AsyncApiJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.asyncapi.md)
- Version: `2.0.1-pr.1717`
- Namespace: `Rocket.Surgery.LaunchPad.Events.AsyncApi.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/eventing/src/Events.AsyncApi/Joints/AsyncApiJoint.cs)
- Implements: `IDovetailJoint`, `IHostCreatedJoint<WebApplication>`, `IServiceJoint`

Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.AsyncApi.Joints;

public sealed class AsyncApiJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IHostCreatedJoint<Microsoft.AspNetCore.Builder.WebApplication>,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

The documents are those of the `Events.EventHostMetadata` registered when the joint runs, so it runs last: a Joint that registers an event host has run by then. An application without Joints calls `AddLaunchPadAsyncApi()` after its hosts' `Add{Host}()`.

An application that maps the documents itself ( `app.MapAsyncApi()`) keeps its own mapping: the joint maps them after the application's endpoints.

## Constructors

- [AsyncApiJoint](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint/constructors.md#constructor)

## Properties

- [Priority](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint/properties.md#priority) : `int` `get` -- Runs after every joint that doesn't say when it runs.

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.
- [Register(IDovetailContext, WebApplication)](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint/methods.md#register-idovetailcontext-webapplication) -- Register the HostCreated part.

## See Also

- `Joints.IServiceJoint`
