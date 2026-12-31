# OpenApiJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.OpenApi](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.openapi.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.OpenApi.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3739-merge.Sha.2d9914cb04bc5347d2b404316af5b036d6bf3b44/openapi/src/OpenApi/Joints/OpenApiJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Registers OpenAPI document generation, with the LaunchPad schema and operation transformers on every document. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.OpenApi.Joints;

public sealed class OpenApiJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Constructors

- [OpenApiJoint](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.openapi/openapijoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.openapi/openapijoint/methods.md#register-idovetailcontext-iservicecollection) -- Registers the specified context.

## See Also

- `Joints.IServiceJoint`
