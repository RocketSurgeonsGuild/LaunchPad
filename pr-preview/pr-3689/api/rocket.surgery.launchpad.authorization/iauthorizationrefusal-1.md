# IAuthorizationRefusal<TResponse>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3689/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1497`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3689-merge.Sha.5eb6657eb2d83b2c90ad6c798d03df5461ccd72d/src/Authorization/IAuthorizationRefusal.cs)

Makes the response that refuses a request: its `Foundation.Unauthorized` or its `Foundation.Forbidden` case. Without one registered for a response, a refusal throws `Foundation.NotAuthenticatedException` or `Foundation.NotAuthorizedException`.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public interface IAuthorizationRefusal<TResponse>
{
    // ...
}
```

## Type Parameters

- `TResponse` -- The response. Keryx passes over the check for a response that doesn't fit a constraint, so there is none.

## Methods

- [Create(Unauthorized)](/LaunchPad/pr-preview/pr-3689/api/rocket.surgery.launchpad.authorization/iauthorizationrefusal-1/methods.md#create-unauthorized) : `TResponse` `abstract` -- Makes the response for a caller who isn't signed in.
- [Create(Forbidden)](/LaunchPad/pr-preview/pr-3689/api/rocket.surgery.launchpad.authorization/iauthorizationrefusal-1/methods.md#create-forbidden) : `TResponse` `abstract` -- Makes the response for a caller who may not send the request.
