# IdempotencyOptionsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyOptionsJoint](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyoptionsjoint.md)
- Kind: `Methods`
- Members: `1`

Checks the application's [IdempotencyOptions](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md) when it starts. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.73b978e73763910df8e134e95e0b6687facf7872/foundation/src/Foundation/Joints/IdempotencyOptionsJoint.cs#L18-L26)

Register the Service part.

```csharp
public sealed class IdempotencyOptionsJoint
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
