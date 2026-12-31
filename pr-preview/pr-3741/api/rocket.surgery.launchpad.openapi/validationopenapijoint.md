# ValidationOpenApiJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.OpenApi](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.openapi.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.OpenApi.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.f6a0ddecaee78f6f48d5d3d98c410a19e34795f8/openapi/src/OpenApi/Joints/ValidationOpenApiJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.OpenApi.Joints;

public sealed class ValidationOpenApiJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

Runs after the [OpenApiJoint](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.openapi/openapijoint.md), which registers the OpenAPI document generation.

## Constructors

- [ValidationOpenApiJoint](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.openapi/validationopenapijoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.openapi/validationopenapijoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- [OpenApiJoint](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.openapi/openapijoint.md)
