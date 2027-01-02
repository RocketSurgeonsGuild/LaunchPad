# DocumentBuildJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.asyncapi.md)
- Type: [DocumentBuildJoint](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.asyncapi/documentbuildjoint.md)
- Kind: `Constructors`
- Members: `1`

Ends a worker service at the moment its host is built while the build writes its documents ( `Events.DocumentBuild`), so nothing of it runs then: none of its hosted services, whoever they are of, and nothing its program does after `ConfigureDovetail()`. Its documents need the services of the host only. Implements the `Joints.IHostCreatedJoint`1`

<a id="constructor"></a>

## DocumentBuildJoint

- Name: `Constructor`

```csharp
public sealed class DocumentBuildJoint
{
    public DocumentBuildJoint()
    {
        // ...
    }
}
```
