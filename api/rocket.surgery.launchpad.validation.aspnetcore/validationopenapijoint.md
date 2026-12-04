# ValidationOpenApiJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Version: `2.0.1-beta.495`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ee6c4ff5fe3958d14a954e5a5de8545ebebfb9e9/src/Validation.AspNetCore/Joints/ValidationOpenApiJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

public class ValidationOpenApiJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

Runs after the `Joints.OpenApiJoint`, which registers the OpenAPI document generation.

## Constructors

- [ValidationOpenApiJoint](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapijoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapijoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.OpenApiJoint`
