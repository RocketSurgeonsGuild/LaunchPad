# CallerServiceScopeExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/Authorization/CallerServiceScopeExtensions.cs)

Opens a service scope with the caller of another one.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public static class CallerServiceScopeExtensions
{
    // ...
}
```

## Methods

- [CreateAsyncScopeWithCallerOf(IServiceScopeFactory, IServiceProvider)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization/callerservicescopeextensions/methods.md#createasyncscopewithcallerof-iservicescopefactory-iserviceprovider) : `AsyncServiceScope` `extension` -- Opens a service scope whose requests are sent by the caller of another scope. A scope that is opened without saying whose it is has no caller, so each request sent in it that not everyone may send is refused.
