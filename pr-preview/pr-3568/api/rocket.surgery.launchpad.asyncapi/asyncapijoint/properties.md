# AsyncApiJoint Properties

- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3568/api/rocket.surgery.launchpad.asyncapi.md)
- Type: [AsyncApiJoint](/LaunchPad/pr-preview/pr-3568/api/rocket.surgery.launchpad.asyncapi/asyncapijoint.md)
- Kind: `Properties`
- Members: `1`

Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3568-merge.Sha.c51ca4828650781e92f400f114d33e68a1cc0f26/src/AsyncApi/Joints/AsyncApiJoint.cs#L38)

Runs after every joint that doesn't say when it runs.

```csharp
public int Priority { get; }
```
