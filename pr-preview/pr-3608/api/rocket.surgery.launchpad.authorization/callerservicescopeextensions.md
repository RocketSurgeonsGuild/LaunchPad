# CallerServiceScopeExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1496`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3608-merge.Sha.e3305b4d43be722c62956a911bc3a58804179c6a/src/Authorization/CallerServiceScopeExtensions.cs)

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

- [CreateAsyncScopeWithCallerOf(IServiceScopeFactory, IServiceProvider)](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.authorization/callerservicescopeextensions/methods.md#createasyncscopewithcallerof-iservicescopefactory-iserviceprovider) : `AsyncServiceScope` `extension` -- Opens a service scope whose requests are sent by the caller of another scope. A scope that is opened in any other way has no caller, so each request sent in it that not everyone may send is refused.
