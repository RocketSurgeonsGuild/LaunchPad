# AuthorizationProbes

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-beta.755`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/foundation/src/Authorization/SelfTest/AuthorizationProbes.cs)

The requests the package sends itself when the host starts, to see that [AuthorizationCheck](/LaunchPad/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) is in the application's pipelines. Only the check answers them; a handler that runs says so. Keryx composes requests with a response, without one and streams separately, so there is one of each.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public static class AuthorizationProbes
{
    // ...
}
```

## Remarks

All are structs, and what they answer is `int?`: a constraint someone adds to the check later, such as `where TResponse : notnull`, takes it out of their pipelines, and the application doesn't start.

## Nested Types

- [Streamed](/LaunchPad/api/rocket.surgery.launchpad.authorization/streamed.md) -- A stream request.
- [WithResponse](/LaunchPad/api/rocket.surgery.launchpad.authorization/withresponse.md) -- A request with a response.
- [WithoutResponse](/LaunchPad/api/rocket.surgery.launchpad.authorization/withoutresponse.md) -- A request with no response.
