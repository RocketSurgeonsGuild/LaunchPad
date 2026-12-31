# IdempotencyOptionsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyOptionsJoint](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.foundation/idempotencyoptionsjoint.md)
- Kind: `Methods`
- Members: `1`

Checks the application's [IdempotencyOptions](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md) when it starts. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3834-merge.Sha.7d739c2bf9387d3b0973ce580c7233e624027be8/foundation/src/Foundation/Joints/IdempotencyOptionsJoint.cs#L18-L26)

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
