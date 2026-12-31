# ValidationOpenApiJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.OpenApi](/LaunchPad/api/rocket.surgery.launchpad.openapi.md)
- Version: `2.0.1-beta.741`
- Namespace: `Rocket.Surgery.LaunchPad.OpenApi.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.463e46d07500b9bdbdd83d7e5487d387306b94fe/openapi/src/OpenApi/Joints/ValidationOpenApiJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`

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

Runs after the [OpenApiJoint](/LaunchPad/api/rocket.surgery.launchpad.openapi/openapijoint.md), which registers the OpenAPI document generation.

## Constructors

- [ValidationOpenApiJoint](/LaunchPad/api/rocket.surgery.launchpad.openapi/validationopenapijoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.openapi/validationopenapijoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- [OpenApiJoint](/LaunchPad/api/rocket.surgery.launchpad.openapi/openapijoint.md)
