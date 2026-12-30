# OpenApiWithoutEndpointsJoint Properties

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [OpenApiWithoutEndpointsJoint](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.aspnetcore/openapiwithoutendpointsjoint.md)
- Kind: `Properties`
- Members: `1`

Takes OpenAPI out of an application without routing, such as a worker service that references a library with HTTP hosts. What describes the operations needs the endpoints of a web application: without them a host that checks its services, as it does in development, isn't built, and the build of an application that writes its documents fails on the OpenAPI ones. Implements the `Joints.IServiceJoint`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.3082c7062c1bd79b5c4ccd6ef5d5cfc49a5e190d/foundation/src/AspNetCore/Joints/OpenApiWithoutEndpointsJoint.cs#L23)

Runs after every joint that doesn't say when it runs, as each library with HTTP hosts registers its own documents, and before those that run last.

```csharp
public int Priority { get; }
```
