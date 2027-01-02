# CallerProviderJoint Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Type: [CallerProviderJoint](/LaunchPad/api/rocket.surgery.launchpad.authorization/callerproviderjoint.md)
- Kind: `Properties`
- Members: `1`

Registers an [ICallerProvider](/LaunchPad/api/rocket.surgery.launchpad.authorization/icallerprovider.md) that knows only whom a scope was given, such as a service identity, where neither the application nor LaunchPad's package for ASP.NET Core registered one. Implements the `Joints.IServiceJoint`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/foundation/src/Authorization/Joints/CallerProviderJoint.cs#L23)

Runs after every joint that doesn't say when it runs.

```csharp
public int Priority { get; }
```
