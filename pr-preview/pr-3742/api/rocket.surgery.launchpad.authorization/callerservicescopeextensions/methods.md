# CallerServiceScopeExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization.md)
- Type: [CallerServiceScopeExtensions](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization/callerservicescopeextensions.md)
- Kind: `Methods`
- Members: `1`

Opens a service scope with the caller of another one.

<a id="createasyncscopewithcallerof"></a>
<a id="createasyncscopewithcallerof-iservicescopefactory-iserviceprovider"></a>

## CreateAsyncScopeWithCallerOf(IServiceScopeFactory, IServiceProvider)

- Name: `CreateAsyncScopeWithCallerOf(IServiceScopeFactory, IServiceProvider)`
- Modifiers: `extension`
- Returns: `AsyncServiceScope`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.e5783604320422aeda43c28a134365191ac04a5b/foundation/src/Authorization/CallerServiceScopeExtensions.cs#L32-L36)

Opens a service scope whose requests are sent by the caller of another scope. A scope that is opened without saying whose it is has no caller, so each request sent in it that not everyone may send is refused.

```csharp
public static class CallerServiceScopeExtensions
{
    public static AsyncServiceScope CreateAsyncScopeWithCallerOf(
        this IServiceScopeFactory scopes,
        IServiceProvider services)
    {
        // ...
    }
}
```

## Parameters

- `scopes` (`IServiceScopeFactory`)
  What opens the scope.
- `services` (`IServiceProvider`)
  The services of the scope whose caller it is, such as the `IServiceProvider` a handler injects.

## Returns

`AsyncServiceScope` -- The scope, which has to be disposed.

## Remarks

The caller is that of the other scope for as long as both last: once either is disposed there is none, so work that goes on after an HTTP request was answered doesn't have the request's user.

## Examples

```csharp
await using var scope = scopes.CreateAsyncScopeWithCallerOf(services);
await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SaveLaunch.Request(launch));
```
