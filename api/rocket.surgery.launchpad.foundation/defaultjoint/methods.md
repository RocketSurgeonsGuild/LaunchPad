# DefaultJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [DefaultJoint](/LaunchPad/api/rocket.surgery.launchpad.foundation/defaultjoint.md)
- Kind: `Methods`
- Members: `1`

The joint every LaunchPad application starts from. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.8d09f001aa04b6ed1c605c9f06274e58e09c8241/src/Foundation/Joints/DefaultJoint.cs#L32-L40)

Registers the specified context.

```csharp
public class DefaultJoint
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
  The joint context.
- `services` (`IServiceCollection`)
  The service collection.

## Exceptions

- `KeyNotFoundException` -- No `ISpecularProvider` was set in `context`.
