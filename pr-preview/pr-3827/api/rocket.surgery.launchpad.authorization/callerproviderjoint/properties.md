# CallerProviderJoint Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.authorization.md)
- Type: [CallerProviderJoint](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.authorization/callerproviderjoint.md)
- Kind: `Properties`
- Members: `1`

Registers an [ICallerProvider](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.authorization/icallerprovider.md) that knows only whom a scope was given, such as a service identity, where neither the application nor LaunchPad's package for ASP.NET Core registered one. Implements the `Joints.IServiceJoint`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/foundation/src/Authorization/Joints/CallerProviderJoint.cs#L23)

Runs after every joint that doesn't say when it runs.

```csharp
public int Priority { get; }
```
