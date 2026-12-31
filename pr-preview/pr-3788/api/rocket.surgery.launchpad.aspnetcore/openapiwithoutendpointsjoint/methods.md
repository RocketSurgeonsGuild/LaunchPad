# OpenApiWithoutEndpointsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [OpenApiWithoutEndpointsJoint](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.aspnetcore/openapiwithoutendpointsjoint.md)
- Kind: `Methods`
- Members: `1`

Takes OpenAPI out of an application without routing, such as a worker service that references a library with HTTP hosts. What describes the operations needs the endpoints of a web application: without them a host that checks its services, as it does in development, isn't built, and the build of an application that writes its documents fails on the OpenAPI ones. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/foundation/src/AspNetCore/Joints/OpenApiWithoutEndpointsJoint.cs#L28-L43)

Register the Service part.

```csharp
public sealed class OpenApiWithoutEndpointsJoint
{
    public void Register(
        IDovetailContext context,
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `services` (`IServiceCollection`)
