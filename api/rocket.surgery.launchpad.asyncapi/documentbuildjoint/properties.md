# DocumentBuildJoint Properties

- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/api/rocket.surgery.launchpad.asyncapi.md)
- Type: [DocumentBuildJoint](/LaunchPad/api/rocket.surgery.launchpad.asyncapi/documentbuildjoint.md)
- Kind: `Properties`
- Members: `1`

Ends a worker service at the moment its host is built while the build writes its documents ( `Events.DocumentBuild`), so nothing of it runs then: none of its hosted services, whoever they are of, and nothing its program does after `ConfigureDovetail()`. Its documents need the services of the host only. Implements the `Joints.IHostCreatedJoint`1`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.874f8ab4c24c3dd1e209caa1d859b1fe1d0f4a15/src/AsyncApi/Joints/DocumentBuildJoint.cs#L32)

Runs before every joint that doesn't say when it runs: those may use what the build doesn't have.

```csharp
public int Priority { get; }
```
