# DocumentBuildJoint Properties

- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.asyncapi.md)
- Type: [DocumentBuildJoint](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.asyncapi/documentbuildjoint.md)
- Kind: `Properties`
- Members: `1`

Ends a worker service at the moment its host is built while the build writes its documents ( `Events.DocumentBuild`), so nothing of it runs then: none of its hosted services, whoever they are of, and nothing its program does after `ConfigureDovetail()`. Its documents need the services of the host only. Implements the `Joints.IHostCreatedJoint`1`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.f310ffcdba6310a330cd32ab064d8e711b2ecdd5/eventing/src/Events.AsyncApi/Joints/DocumentBuildJoint.cs#L29)

Runs before every joint that doesn't say when it runs: those may use what the build doesn't have.

```csharp
public int Priority { get; }
```
