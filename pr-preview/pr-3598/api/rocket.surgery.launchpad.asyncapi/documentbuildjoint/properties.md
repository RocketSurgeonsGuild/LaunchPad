# DocumentBuildJoint Properties

- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.asyncapi.md)
- Type: [DocumentBuildJoint](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.asyncapi/documentbuildjoint.md)
- Kind: `Properties`
- Members: `1`

Ends a worker service at the moment its host is built while the build writes its documents ( `Events.DocumentBuild`), so nothing of it runs then: none of its hosted services, whoever they are of, and nothing its program does after `ConfigureDovetail()`. Its documents need the services of the host only. Implements the `Joints.IHostCreatedJoint`1`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3598-merge.Sha.88c479221a2329208457a8ffb201b18fbe73f349/src/AsyncApi/Joints/DocumentBuildJoint.cs#L32)

Runs before every joint that doesn't say when it runs: those may use what the build doesn't have.

```csharp
public int Priority { get; }
```
