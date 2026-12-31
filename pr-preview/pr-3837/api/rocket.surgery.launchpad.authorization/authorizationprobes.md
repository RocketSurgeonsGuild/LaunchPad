# AuthorizationProbes

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3837-merge.Sha.5a342e3c4802c064c5c717d0a5a555ec2b462d03/foundation/src/Authorization/SelfTest/AuthorizationProbes.cs)

The requests the package sends itself when the host starts, to see that [AuthorizationCheck](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) is in the application's pipelines. Only the check answers them; a handler that runs says so. Keryx composes requests with a response, without one and streams separately, so there is one of each.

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

- [Streamed](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization/streamed.md) -- A stream request.
- [WithResponse](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization/withresponse.md) -- A request with a response.
- [WithoutResponse](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization/withoutresponse.md) -- A request with no response.
