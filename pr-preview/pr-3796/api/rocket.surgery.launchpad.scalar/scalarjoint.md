# ScalarJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Scalar](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.scalar.md)
- Version: `2.0.1-pr.1531`
- Namespace: `Rocket.Surgery.LaunchPad.Scalar.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3796-merge.Sha.c93340c028779895f3b240b344fb945e8d5d86c5/openapi/src/Scalar/Joints/ScalarJoint.cs)
- Implements: `IDovetailJoint`, `IHostCreatedJoint<WebApplication>`, `IServiceJoint`

Serves the application's OpenAPI documents at `/openapi/{documentName}.json` and the Scalar viewer at `/scalar`, in every environment, with every document in the viewer: the `v1` document and one for each audience and version of the operations ( `LaunchPadOpenApiDocumentsJoint`), then each `AspNetCore.ApiDocument` another package or the application registered. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Scalar.Joints;

public sealed class ScalarJoint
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

The viewer opens the first document it lists, so the OpenAPI documents come first whatever order the joints ran in, and of those the ones that have an endpoint.

## Constructors

- [ScalarJoint](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.scalar/scalarjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.scalar/scalarjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.
- [Register(IDovetailContext, WebApplication)](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.scalar/scalarjoint/methods.md#register-idovetailcontext-webapplication) -- Register the HostCreated part.

## See Also

- `Joints.IServiceJoint`
- `Joints.OpenApiJoint`
