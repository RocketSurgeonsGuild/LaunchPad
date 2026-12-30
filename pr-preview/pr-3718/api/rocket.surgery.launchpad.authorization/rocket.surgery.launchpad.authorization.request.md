# Request

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1709`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Authorization/SelfTest/AuthorizationProbes.cs)
- Implements: `IRequest<int?>`, `IAuthorizationProbe`

The request.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed readonly struct Request
    : Keryx.IRequest<int?>,
      Rocket.Surgery.LaunchPad.Authorization.IAuthorizationProbe
{
    // ...
}
```
