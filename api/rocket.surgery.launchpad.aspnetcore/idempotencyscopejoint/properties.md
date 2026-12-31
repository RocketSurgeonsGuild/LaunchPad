# IdempotencyScopeJoint Properties

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [IdempotencyScopeJoint](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/idempotencyscopejoint.md)
- Kind: `Properties`
- Members: `1`

Scopes idempotency keys to the authenticated user who sends them: registers [UserIdempotencyScope](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md) as the `Foundation.IIdempotencyScope`, unless the application registered its own. An application that registers its own after this joint replaces it too. Implements the `Joints.IServiceJoint`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.73b978e73763910df8e134e95e0b6687facf7872/foundation/src/AspNetCore/Joints/IdempotencyScopeJoint.cs#L25)

Runs after every joint that doesn't say when it runs.

```csharp
public int Priority { get; }
```
