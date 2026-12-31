# Request

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-beta.741`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.463e46d07500b9bdbdd83d7e5487d387306b94fe/foundation/src/Authorization/SelfTest/AuthorizationProbes.cs)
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
