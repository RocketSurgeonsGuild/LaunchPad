# OpenApiWithoutEndpointsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1686`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.9628c6da2ac4002948f101fed0b3d70a31419f37/foundation/src/AspNetCore/Joints/OpenApiWithoutEndpointsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Takes OpenAPI out of an application without routing, such as a worker service that references a library with HTTP hosts. What describes the operations needs the endpoints of a web application: without them a host that checks its services, as it does in development, isn't built, and the build of an application that writes its documents fails on the OpenAPI ones. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

public sealed class OpenApiWithoutEndpointsJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Constructors

- [OpenApiWithoutEndpointsJoint](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.aspnetcore/openapiwithoutendpointsjoint/constructors.md#constructor)

## Properties

- [Priority](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.aspnetcore/openapiwithoutendpointsjoint/properties.md#priority) : `int` `get` -- Runs after every joint that doesn't say when it runs, as each library with HTTP hosts registers its own documents, and before those that run last.

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.aspnetcore/openapiwithoutendpointsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
