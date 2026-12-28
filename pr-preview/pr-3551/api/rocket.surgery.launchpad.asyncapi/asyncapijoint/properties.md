# AsyncApiJoint Properties

- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.asyncapi.md)
- Type: [AsyncApiJoint](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.asyncapi/asyncapijoint.md)
- Kind: `Properties`
- Members: `1`

Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.a60b15988451e168c2f58fe8f0541d65e1617c8d/src/AsyncApi/Joints/AsyncApiJoint.cs#L38)

Runs after every joint that doesn't say when it runs.

```csharp
public int Priority { get; }
```
