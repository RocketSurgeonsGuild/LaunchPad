# ValidationOpenApiJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.OpenApi](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.openapi.md)
- Version: `2.0.1-pr.1796`
- Namespace: `Rocket.Surgery.LaunchPad.OpenApi.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.c595880d89d2626669e342618b94c00ad97015ac/openapi/src/OpenApi/Joints/ValidationOpenApiJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`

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

Runs after the [OpenApiJoint](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.openapi/openapijoint.md), which registers the OpenAPI document generation.

## Constructors

- [ValidationOpenApiJoint](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.openapi/validationopenapijoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.openapi/validationopenapijoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- [OpenApiJoint](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.openapi/openapijoint.md)
