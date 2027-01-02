# ServiceIdentityServiceScopeExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization.md)
- Type: [ServiceIdentityServiceScopeExtensions](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/serviceidentityservicescopeextensions.md)
- Kind: `Methods`
- Members: `2`

Opens a service scope for work that has no user, and says who does it.

<a id="createasyncscope"></a>
<a id="createasyncscope-iservicescopefactory-serviceidentity"></a>

## CreateAsyncScope(IServiceScopeFactory, ServiceIdentity)

- Name: `CreateAsyncScope(IServiceScopeFactory, ServiceIdentity)`
- Modifiers: `extension`
- Returns: `AsyncServiceScope`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/foundation/src/Authorization/ServiceIdentityServiceScopeExtensions.cs#L21)

Opens a service scope whose requests are sent by a service.

```csharp
public static class ServiceIdentityServiceScopeExtensions
{
    public static AsyncServiceScope CreateAsyncScope(
        this IServiceScopeFactory scopes,
        ServiceIdentity identity)
    {
        // ...
    }
}
```

## Parameters

- `scopes` (`IServiceScopeFactory`)
  What opens the scope.
- `identity` ([ServiceIdentity](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/serviceidentity.md))
  Who the service is, and what it may do.

## Returns

`AsyncServiceScope` -- The scope, which has to be disposed.

<a id="createscope"></a>
<a id="createscope-iservicescopefactory-serviceidentity"></a>

## CreateScope(IServiceScopeFactory, ServiceIdentity)

- Name: `CreateScope(IServiceScopeFactory, ServiceIdentity)`
- Modifiers: `extension`
- Returns: `IServiceScope`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/foundation/src/Authorization/ServiceIdentityServiceScopeExtensions.cs#L31-L35)

Opens a service scope whose requests are sent by a service.

```csharp
public static class ServiceIdentityServiceScopeExtensions
{
    public static IServiceScope CreateScope(
        this IServiceScopeFactory scopes,
        ServiceIdentity identity)
    {
        // ...
    }
}
```

## Parameters

- `scopes` (`IServiceScopeFactory`)
  What opens the scope.
- `identity` ([ServiceIdentity](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/serviceidentity.md))
  Who the service is, and what it may do.

## Returns

`IServiceScope` -- The scope, which has to be disposed.
