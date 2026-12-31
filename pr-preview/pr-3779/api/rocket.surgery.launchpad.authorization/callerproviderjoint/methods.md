# CallerProviderJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.authorization.md)
- Type: [CallerProviderJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.authorization/callerproviderjoint.md)
- Kind: `Methods`
- Members: `1`

Registers an [ICallerProvider](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.authorization/icallerprovider.md) that knows only whom a scope was given, such as a service identity, where neither the application nor LaunchPad's package for ASP.NET Core registered one. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/foundation/src/Authorization/Joints/CallerProviderJoint.cs#L28-L30)

Register the Service part.

```csharp
public sealed class CallerProviderJoint
{
    public void Register(
        IDovetailContext context,
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `services` (`IServiceCollection`)
