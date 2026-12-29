# ValidationGrpcJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.Grpc](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.validation.grpc.md)
- Type: [ValidationGrpcJoint](/LaunchPad/pr-preview/pr-3587/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint.md)
- Kind: `Methods`
- Members: `1`

Turns a `Validation.ValidationFailedException` into an `StatusCode.InvalidArgument` status with the failures in a trailer, and sends the warnings of a call that succeeded in a trailer too. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3587-merge.Sha.c1c504fb07d7a5ad186716671d297322fbb23e9a/src/Validation.Grpc/Joints/ValidationGrpcJoint.cs#L31-L33)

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
