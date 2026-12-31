# Request

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/foundation/src/Authorization/SelfTest/AuthorizationProbes.cs)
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
