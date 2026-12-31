# ValidationOpenApiJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.OpenApi](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.openapi.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.OpenApi.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/openapi/src/OpenApi/Joints/ValidationOpenApiJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`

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

Runs after the [OpenApiJoint](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.openapi/openapijoint.md), which registers the OpenAPI document generation.

## Constructors

- [ValidationOpenApiJoint](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.openapi/validationopenapijoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.openapi/validationopenapijoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- [OpenApiJoint](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.openapi/openapijoint.md)
