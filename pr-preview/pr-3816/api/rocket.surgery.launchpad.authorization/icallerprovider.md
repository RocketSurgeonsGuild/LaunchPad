# ICallerProvider

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3816-merge.Sha.a495d1c17580ed2c3822ea7e76e2e343c0d0ee47/foundation/src/Authorization/ICallerProvider.cs)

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

An application on a host LaunchPad doesn't know registers its own. Without one the only callers are those a scope was given, such as a [ServiceIdentity](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.authorization/serviceidentity.md), and any other request with an access rule is refused.

The mediator asks a scope that was given a caller for that one first. A provider of the application's own isn't told, so a service that asks the provider doesn't see a service identity.

## Methods

- [GetCallerAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.authorization/icallerprovider/methods.md#getcallerasync-cancellationtoken) : `ValueTask<ClaimsPrincipal?>` `abstract` -- Who the caller is now.
