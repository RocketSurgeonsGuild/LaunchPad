# ScalarJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Scalar](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.scalar.md)
- Version: `2.0.1-pr.1379`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3463-merge.Sha.e43178c13ecf4b2d814b8c5f295474d227c1a2ff/src/Scalar/Joints/ScalarJoint.cs)
- Implements: `IDovetailJoint`, `IHostCreatedJoint<WebApplication>`, `IServiceJoint`

Serves the application's OpenAPI documents at `/openapi/{documentName}.json` and the Scalar viewer at `/scalar`, in every environment, with every document in the viewer: the `v1` document and one for each audience and version of the operations ( `LaunchPadOpenApiDocumentsJoint`). Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

public class ScalarJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IHostCreatedJoint<Microsoft.AspNetCore.Builder.WebApplication>,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

Runs after the `Joints.OpenApiJoint`, which registers the OpenAPI document generation.

An application that maps the documents itself ( `app.MapOpenApi()`) keeps its own mapping: the joint maps them after the application's endpoints, so they don't conflict. An application that doesn't want its documents published leaves this package out ( `LaunchPadEnableScalar=false`) and maps the documents it chooses.

## Constructors

- [ScalarJoint](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.scalar/scalarjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.scalar/scalarjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.
- [Register(IDovetailContext, WebApplication)](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.scalar/scalarjoint/methods.md#register-idovetailcontext-webapplication) -- Register the HostCreated part.

## See Also

- `Joints.IServiceJoint`
- `Joints.OpenApiJoint`
