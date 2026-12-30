# DocumentBuildJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.asyncapi.md)
- Type: [DocumentBuildJoint](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.asyncapi/documentbuildjoint.md)
- Kind: `Methods`
- Members: `1`

Ends a worker service at the moment its host is built while the build writes its documents ( `Events.DocumentBuild`), so nothing of it runs then: none of its hosted services, whoever they are of, and nothing its program does after `ConfigureDovetail()`. Its documents need the services of the host only. Implements the `Joints.IHostCreatedJoint`1`

<a id="register"></a>
<a id="register-idovetailcontext-ihost"></a>

## Register(IDovetailContext, IHost)

- Name: `Register(IDovetailContext, IHost)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2c2f48de87432074434a9589b1f2c44f0fc87234/eventing/src/AsyncApi/Joints/DocumentBuildJoint.cs#L37-L39)

Register the HostCreated part.

```csharp
public class DocumentBuildJoint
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
