# DocumentBuildJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.asyncapi.md)
- Type: [DocumentBuildJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.events.asyncapi/documentbuildjoint.md)
- Kind: `Methods`
- Members: `1`

Ends a worker service at the moment its host is built while the build writes its documents ( `Events.DocumentBuild`), so nothing of it runs then: none of its hosted services, whoever they are of, and nothing its program does after `ConfigureDovetail()`. Its documents need the services of the host only. Implements the `Joints.IHostCreatedJoint`1`

<a id="register"></a>
<a id="register-idovetailcontext-ihost"></a>

## Register(IDovetailContext, IHost)

- Name: `Register(IDovetailContext, IHost)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/eventing/src/Events.AsyncApi/Joints/DocumentBuildJoint.cs#L34-L36)

Register the HostCreated part.

```csharp
public sealed class DocumentBuildJoint
{
    public void Register(
        IDovetailContext context,
        IHost host)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `host` (`IHost`)
