# AsyncApiJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3821/api/rocket.surgery.launchpad.events.asyncapi.md)
- Type: [AsyncApiJoint](/LaunchPad/pr-preview/pr-3821/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint.md)
- Kind: `Constructors`
- Members: `1`

Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

<a id="constructor"></a>

## AsyncApiJoint

- Name: `Constructor`

```csharp
public sealed class AsyncApiJoint
{
    public AsyncApiJoint()
    {
        // ...
    }
}
```
