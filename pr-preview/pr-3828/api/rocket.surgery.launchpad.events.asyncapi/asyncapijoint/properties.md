# AsyncApiJoint Properties

- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.events.asyncapi.md)
- Type: [AsyncApiJoint](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint.md)
- Kind: `Properties`
- Members: `1`

Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

<a id="priority"></a>

## Priority

- Name: `Priority`
- Modifiers: `get`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3828-merge.Sha.0a3b373f2d96677d2345448485586ef7e60068b3/eventing/src/Events.AsyncApi/Joints/AsyncApiJoint.cs#L35)

Runs after every joint that doesn't say when it runs.

```csharp
public int Priority { get; }
```
