# AccessGuard

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1577`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/foundation/src/Authorization/AccessGuard.cs)
- Implements: `IDisposable`

Decides whether a request may run in one service scope. [AuthorizationCheck](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) can't run without it, so an application that doesn't apply the package's joint can't send a request.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class AccessGuard
    : System.IDisposable
{
    // ...
}
```

## Remarks

It keeps no answer: everything is asked again for each request.

## Methods

- [Dispose](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.authorization/accessguard/methods.md#dispose) -- Ends the caller of the scope.
