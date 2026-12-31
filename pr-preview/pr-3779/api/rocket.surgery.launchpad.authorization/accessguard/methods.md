# AccessGuard Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.authorization.md)
- Type: [AccessGuard](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.authorization/accessguard.md)
- Kind: `Methods`
- Members: `1`

Decides whether a request may run in one service scope. [AuthorizationCheck](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) can't run without it, so an application that doesn't apply the package's joint can't send a request.

<a id="dispose"></a>

## Dispose

- Name: `Dispose`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/foundation/src/Authorization/AccessGuard.cs#L51-L53)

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
