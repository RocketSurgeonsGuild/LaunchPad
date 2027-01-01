# Request

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1589`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/foundation/src/Authorization/SelfTest/AuthorizationProbes.cs)
- Implements: `IStreamRequest<int?>`, `IAuthorizationProbe`

The request.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed readonly struct Request
    : Keryx.IStreamRequest<int?>,
      Rocket.Surgery.LaunchPad.Authorization.IAuthorizationProbe
{
    // ...
}
```
