# ValidationGrpcJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation.Grpc](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.validation.grpc.md)
- Type: [ValidationGrpcJoint](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint.md)
- Kind: `Constructors`
- Members: `1`

Turns a `Validation.ValidationFailedException` into an `StatusCode.InvalidArgument` status with the failures in a trailer, and sends the warnings of a call in a trailer too, whether it succeeded or not. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## ValidationGrpcJoint

- Name: `Constructor`

```csharp
public sealed class ValidationGrpcJoint
{
    public ValidationGrpcJoint()
    {
        // ...
    }
}
```
