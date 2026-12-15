# IdempotencyScopeJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3462/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [IdempotencyScopeJoint](/LaunchPad/pr-preview/pr-3462/api/rocket.surgery.launchpad.aspnetcore/idempotencyscopejoint.md)
- Kind: `Methods`
- Members: `1`

Scopes idempotency keys to the authenticated user who sends them: registers [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3462/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md) as the `Foundation.IIdempotencyScope`, unless the application registered its own. An application that registers its own after this joint replaces it too. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3462-merge.Sha.ba3c5a053d044e285ecc15a93aba6df94f5cd832/src/AspNetCore/Joints/IdempotencyScopeJoint.cs#L23-L25)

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
