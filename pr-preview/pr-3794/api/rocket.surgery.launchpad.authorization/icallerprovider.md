# ICallerProvider

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3794-merge.Sha.62692baa2ca1ec8fe8c93736580a3c230de85c0a/foundation/src/Authorization/ICallerProvider.cs)

Says who the caller of its service scope is. LaunchPad asks it for every request that is sent in the scope, open ones too, and remembers nothing, so a caller that changes within the scope is seen.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public interface ICallerProvider
{
    // ...
}
```

## Remarks

Register it as a scoped service. It answers for its own scope only and never from what happens to run around the request: an `HttpContext`, or anything else that flows with the call, can be somebody else's.

A caller ends with its scope, so a provider answers nobody once its scope is disposed. The mediator doesn't ask after that either, but other code that holds the provider could.

An application on a host LaunchPad doesn't know registers its own. Without one there is no caller, and every request with an access rule is refused.

## Methods

- [GetCallerAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization/icallerprovider/methods.md#getcallerasync-cancellationtoken) : `ValueTask<ClaimsPrincipal?>` `abstract` -- Who the caller is now.
