# ValidationGrpcJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Grpc](/LaunchPad/api/rocket.surgery.launchpad.validation.grpc.md)
- Version: `2.0.1-beta.735`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Grpc.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.2b52b3069afe672e43bc9aa68ec1b18f52999bdf/grpc/src/Validation.Grpc/Joints/ValidationGrpcJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Turns a `Validation.ValidationFailedException` into an `StatusCode.InvalidArgument` status with the failures in a trailer, and sends the warnings of a call in a trailer too, whether it succeeded or not. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Grpc.Joints;

public sealed class ValidationGrpcJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

Runs after the `Joints.GrpcJoint`, so its interceptor is added after, and so runs inside, the exception interceptors that joint adds: the failure is already an `Core.RpcException` when they see it.

## Constructors

- [ValidationGrpcJoint](/LaunchPad/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.GrpcJoint`
