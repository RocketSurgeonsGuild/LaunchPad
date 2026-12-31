# Request

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1928`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/foundation/src/Authorization/SelfTest/AuthorizationProbes.cs)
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
