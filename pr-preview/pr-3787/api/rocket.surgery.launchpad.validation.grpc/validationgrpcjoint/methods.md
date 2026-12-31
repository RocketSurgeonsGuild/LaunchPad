# ValidationGrpcJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.Grpc](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.validation.grpc.md)
- Type: [ValidationGrpcJoint](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint.md)
- Kind: `Methods`
- Members: `1`

Turns a `Validation.ValidationFailedException` into an `StatusCode.InvalidArgument` status with the failures in a trailer, and sends the warnings of a call in a trailer too, whether it succeeded or not. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/grpc/src/Validation.Grpc/Joints/ValidationGrpcJoint.cs#L30-L32)

Register the Service part.

```csharp
public sealed class ValidationGrpcJoint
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
