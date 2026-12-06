# ValidationGrpcJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.Grpc](/LaunchPad/pr-preview/pr-3400/api/rocket.surgery.launchpad.validation.grpc.md)
- Type: [ValidationGrpcJoint](/LaunchPad/pr-preview/pr-3400/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint.md)
- Kind: `Methods`
- Members: `1`

Turns a `Validation.ValidationFailedException` into an `StatusCode.InvalidArgument` status with the failures in a trailer, and sends the warnings of a call that succeeded in a trailer too. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3400-merge.Sha.4c9ec7db4586a6937f42cccd416ed8af5966c816/src/Validation.Grpc/Joints/ValidationGrpcJoint.cs#L31-L33)

Register the Service part.

```csharp
public class ValidationGrpcJoint
{
    public void Register(
        IDovetailContext context,
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `services` (`IServiceCollection`)
