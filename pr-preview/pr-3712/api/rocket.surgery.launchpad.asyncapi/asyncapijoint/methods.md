# AsyncApiJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AsyncApi](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.asyncapi.md)
- Type: [AsyncApiJoint](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.asyncapi/asyncapijoint.md)
- Kind: `Methods`
- Members: `2`

Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/eventing/src/AsyncApi/Joints/AsyncApiJoint.cs#L46-L50)

Register the Service part.

```csharp
public class AsyncApiJoint
{
    public void Register(
        IDovetailContext context,
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `services` (`IServiceCollection`)

<a id="register-idovetailcontext-webapplication"></a>

## Register(IDovetailContext, WebApplication)

- Name: `Register(IDovetailContext, WebApplication)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/eventing/src/AsyncApi/Joints/AsyncApiJoint.cs#L55-L58)

Register the HostCreated part.

```csharp
public class AsyncApiJoint
{
    public void Register(
        IDovetailContext context,
        WebApplication host)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `host` (`WebApplication`)
