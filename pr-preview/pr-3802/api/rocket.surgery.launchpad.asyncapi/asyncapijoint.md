# AsyncApiJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.asyncapi.md)
- Version: `2.0.1-pr.1521`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3802-merge.Sha.f192051d59085877bfd3f2a467cb6b10fd02b0a1/eventing/src/AsyncApi/Joints/AsyncApiJoint.cs)
- Implements: `IDovetailJoint`, `IHostCreatedJoint<WebApplication>`, `IServiceJoint`

Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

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

- [AsyncApiJoint](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.asyncapi/asyncapijoint/constructors.md#constructor)

## Properties

- [Priority](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.asyncapi/asyncapijoint/properties.md#priority) : `int` `get` -- Runs after every joint that doesn't say when it runs.

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.asyncapi/asyncapijoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.
- [Register(IDovetailContext, WebApplication)](/LaunchPad/pr-preview/pr-3802/api/rocket.surgery.launchpad.asyncapi/asyncapijoint/methods.md#register-idovetailcontext-webapplication) -- Register the HostCreated part.

## See Also

- `Joints.IServiceJoint`
