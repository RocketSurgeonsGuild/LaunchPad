# IdempotencyScopeJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [IdempotencyScopeJoint](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/idempotencyscopejoint.md)
- Kind: `Constructors`
- Members: `1`

Scopes idempotency keys to the authenticated user who sends them: registers [UserIdempotencyScope](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md) as the `Foundation.IIdempotencyScope`, unless the application registered its own. An application that registers its own after this joint replaces it too. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## IdempotencyScopeJoint

- Name: `Constructor`

```csharp
public sealed class IdempotencyScopeJoint
{
    public IdempotencyScopeJoint()
    {
        // ...
    }
}
```
