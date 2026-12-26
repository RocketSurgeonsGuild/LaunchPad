# IdempotencyScopeJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [IdempotencyScopeJoint](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/idempotencyscopejoint.md)
- Kind: `Methods`
- Members: `1`

Scopes idempotency keys to the authenticated user who sends them: registers [UserIdempotencyScope](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md) as the `Foundation.IIdempotencyScope`, unless the application registered its own. An application that registers its own after this joint replaces it too. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.8d09f001aa04b6ed1c605c9f06274e58e09c8241/src/AspNetCore/Joints/IdempotencyScopeJoint.cs#L23-L25)

Register the Service part.

```csharp
public class IdempotencyScopeJoint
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
