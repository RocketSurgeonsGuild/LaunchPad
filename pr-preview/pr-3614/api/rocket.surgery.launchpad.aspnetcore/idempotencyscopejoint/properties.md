# IdempotencyScopeJoint Properties

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [IdempotencyScopeJoint](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.aspnetcore/idempotencyscopejoint.md)
- Kind: `Properties`
- Members: `1`

Scopes idempotency keys to the authenticated user who sends them: registers [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md) as the `Foundation.IIdempotencyScope`, unless the application registered its own. An application that registers its own after this joint replaces it too. Implements the `Joints.IServiceJoint`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3614-merge.Sha.d3d9e08306d447be42ce5970c1c5e85a3e0c6bf4/src/AspNetCore/Joints/IdempotencyScopeJoint.cs#L25)

Runs after every joint that doesn't say when it runs.

```csharp
public int Priority { get; }
```
