# ValidationLimitsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3735/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationLimitsJoint](/LaunchPad/pr-preview/pr-3735/api/rocket.surgery.launchpad.foundation/validationlimitsjoint.md)
- Kind: `Methods`
- Members: `1`

Checks the application's [ValidationLimits](/LaunchPad/pr-preview/pr-3735/api/rocket.surgery.launchpad.foundation/validationlimits.md) when it starts. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3735-merge.Sha.131c889344004a785d186f1a0cb64c8e7f0b2535/foundation/src/Foundation/Joints/ValidationLimitsJoint.cs#L20-L34)

Register the Service part.

```csharp
public sealed class ValidationLimitsJoint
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
