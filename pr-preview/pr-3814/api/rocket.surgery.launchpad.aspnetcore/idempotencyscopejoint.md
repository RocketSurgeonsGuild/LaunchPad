# IdempotencyScopeJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3814-merge.Sha.390d318c365bebc7cf08bbc729f77adf6bb117a4/foundation/src/AspNetCore/Joints/IdempotencyScopeJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Scopes idempotency keys to the authenticated user who sends them: registers [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md) as the `Foundation.IIdempotencyScope`, unless the application registered its own. An application that registers its own after this joint replaces it too. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

public sealed class IdempotencyScopeJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

It runs after every joint that doesn't say when it runs, so that the scope of `Rocket.Surgery.LaunchPad.Authorization`, which knows the caller its check used, comes first where an application has that package.

## Constructors

- [IdempotencyScopeJoint](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.aspnetcore/idempotencyscopejoint/constructors.md#constructor)

## Properties

- [Priority](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.aspnetcore/idempotencyscopejoint/properties.md#priority) : `int` `get` -- Runs after every joint that doesn't say when it runs.

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.aspnetcore/idempotencyscopejoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
