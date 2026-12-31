# AccessGuard Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.authorization.md)
- Type: [AccessGuard](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.authorization/accessguard.md)
- Kind: `Methods`
- Members: `1`

Decides whether a request may run in one service scope. [AuthorizationCheck](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) can't run without it, so an application that doesn't apply the package's joint can't send a request.

<a id="dispose"></a>

## Dispose

- Name: `Dispose`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3842-merge.Sha.028b7d0621e49c0bc7c908da85f0e2f953568ac9/foundation/src/Authorization/AccessGuard.cs#L51-L53)

Ends the caller of the scope.

```csharp
public sealed class AccessGuard
{
    public void Dispose()
    {
        // ...
    }
}
```
