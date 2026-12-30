# ServiceIdentityServiceScopeExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-beta.670`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.874f8ab4c24c3dd1e209caa1d859b1fe1d0f4a15/src/Authorization/ServiceIdentityServiceScopeExtensions.cs)

Opens a service scope for work that has no user, and says who does it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public static class ServiceIdentityServiceScopeExtensions
{
    // ...
}
```

## Remarks

The identity belongs to the new scope and ends with it. A scope that exists can't be given one, and a scope that is opened within this one has no caller.

## Methods

- [CreateAsyncScope(IServiceScopeFactory, ServiceIdentity)](/LaunchPad/api/rocket.surgery.launchpad.authorization/serviceidentityservicescopeextensions/methods.md#createasyncscope-iservicescopefactory-serviceidentity) : `AsyncServiceScope` `extension` -- Opens a service scope whose requests are sent by a service.
- [CreateScope(IServiceScopeFactory, ServiceIdentity)](/LaunchPad/api/rocket.surgery.launchpad.authorization/serviceidentityservicescopeextensions/methods.md#createscope-iservicescopefactory-serviceidentity) : `IServiceScope` `extension` -- Opens a service scope whose requests are sent by a service.
