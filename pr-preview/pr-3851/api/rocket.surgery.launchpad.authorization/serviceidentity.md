# ServiceIdentity

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1617`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/foundation/src/Authorization/ServiceIdentity.cs)

Who background work is: a name and the scopes it has. Open a service scope with one, and the requests sent in that scope are the service's.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class ServiceIdentity
{
    // ...
}
```

## Remarks

LaunchPad never uses one by itself. A request without a user is refused, and work that does more than its user may says so in the line that opens its scope.

Nothing verifies the name: it is the application's own code speaking for itself. Don't open a scope with one for a call that comes from outside, or every caller gets the rights of the service.

## Constructors

- [ServiceIdentity(string, string[])](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/serviceidentity/constructors.md#constructor-string-string) -- A service identity.

## Properties

- [Claims](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/serviceidentity/properties.md#claims) : `IReadOnlyList<Claim>` `get; init` -- What else a policy can ask it for. There is nothing by default.
- [Name](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/serviceidentity/properties.md#name) : `string` `get` -- The name of the service.
- [Scopes](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/serviceidentity/properties.md#scopes) : `IReadOnlyList<string>` `get` -- The scopes it has. A role among its [ServiceIdentity.Claims](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/serviceidentity/properties.md#claims) adds none.

## Examples

```csharp
await using var scope = scopes.CreateAsyncScope(new ServiceIdentity("launch-watcher", "rockets:read"));
await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ListRockets.Request(), cancellationToken);
```
