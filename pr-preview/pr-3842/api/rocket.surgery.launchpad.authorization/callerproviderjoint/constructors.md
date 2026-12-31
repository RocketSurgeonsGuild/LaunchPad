# CallerProviderJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.authorization.md)
- Type: [CallerProviderJoint](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.authorization/callerproviderjoint.md)
- Kind: `Constructors`
- Members: `1`

Registers an [ICallerProvider](/LaunchPad/pr-preview/pr-3842/api/rocket.surgery.launchpad.authorization/icallerprovider.md) that knows only whom a scope was given, such as a service identity, where neither the application nor LaunchPad's package for ASP.NET Core registered one. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## CallerProviderJoint

- Name: `Constructor`

```csharp
public sealed class CallerProviderJoint
{
    public CallerProviderJoint()
    {
        // ...
    }
}
```
