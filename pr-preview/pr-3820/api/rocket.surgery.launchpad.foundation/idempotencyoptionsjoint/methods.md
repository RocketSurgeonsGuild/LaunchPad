# IdempotencyOptionsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyOptionsJoint](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/idempotencyoptionsjoint.md)
- Kind: `Methods`
- Members: `1`

Checks the application's [IdempotencyOptions](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md) when it starts. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Joints/IdempotencyOptionsJoint.cs#L18-L26)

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
