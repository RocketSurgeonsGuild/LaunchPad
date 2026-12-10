# ValidationGrpcJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Grpc](/LaunchPad/pr-preview/pr-3412/api/rocket.surgery.launchpad.validation.grpc.md)
- Version: `2.0.1-pr.1341`
- Namespace: `Rocket.Surgery.LaunchPad.Grpc.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3412-merge.Sha.589b399b5538bc459a0392e203bb0798c2370fea/src/Validation.Grpc/Joints/ValidationGrpcJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Turns a `Validation.ValidationFailedException` into an `StatusCode.InvalidArgument` status with the failures in a trailer, and sends the warnings of a call that succeeded in a trailer too. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Grpc.Joints;

public class ValidationGrpcJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

Runs after the `Joints.GrpcJoint`, so its interceptor is added after, and so runs inside, the exception interceptors that joint adds: the failure is already an `Core.RpcException` when they see it.

## Constructors

- [ValidationGrpcJoint](/LaunchPad/pr-preview/pr-3412/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3412/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.GrpcJoint`
