# ValidationLimitsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3846/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationLimitsJoint](/LaunchPad/pr-preview/pr-3846/api/rocket.surgery.launchpad.foundation/validationlimitsjoint.md)
- Kind: `Methods`
- Members: `1`

Checks the application's [ValidationLimits](/LaunchPad/pr-preview/pr-3846/api/rocket.surgery.launchpad.foundation/validationlimits.md) when it starts. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3846-merge.Sha.906542b2df2a8c222f2bd6b7a65fd8c6bdbb213e/foundation/src/Foundation/Joints/ValidationLimitsJoint.cs#L20-L34)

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
