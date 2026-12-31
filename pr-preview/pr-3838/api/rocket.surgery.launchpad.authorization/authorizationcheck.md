# AuthorizationCheck

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1577`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/foundation/src/Authorization/AuthorizationCheck.cs)

Refuses a request whose access rules its caller doesn't meet, in every pipeline of every application that has this package, before any other behavior runs ( `docs/adr/0022-a-request-states-who-may-send-it.md`).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public static class AuthorizationCheck
{
    // ...
}
```

## Remarks

A refused request is answered with the `Foundation.Unauthorized` or `Foundation.Forbidden` case of its response. A request with no response, a stream, and a response without an `Authorization.IAuthorizationRefusal`1` throw `Foundation.NotAuthenticatedException` or `Foundation.NotAuthorizedException`, a stream when its first item is asked for.

The methods have no constraints but Keryx's own. Keryx leaves a behavior out of the pipeline of a request that doesn't fit its constraints, without a word, and the request would run unchecked.

## Methods

- [Handle(TRequest, TNext, AccessGuard, CancellationToken, IAuthorizationRefusal<TResponse>)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.authorization/authorizationcheck/methods.md#handle-trequest-tnext-accessguard-cancellationtoken-iauthorizationrefusal-tresponse) : `ValueTask<TResponse>` `static` -- Checks a request with a response.
- [Handle(TRequest, TNext, AccessGuard, CancellationToken)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.authorization/authorizationcheck/methods.md#handle-trequest-tnext-accessguard-cancellationtoken) : `ValueTask` `static` -- Checks a request with no response.
- [HandleAsync(TRequest, TNext, AccessGuard, CancellationToken)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.authorization/authorizationcheck/methods.md#handleasync-trequest-tnext-accessguard-cancellationtoken) : `IAsyncEnumerable<TItem>` `static` -- Checks a stream request when its first item is asked for.
