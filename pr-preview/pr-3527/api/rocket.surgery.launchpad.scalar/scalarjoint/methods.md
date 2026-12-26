# ScalarJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Scalar](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.scalar.md)
- Type: [ScalarJoint](/LaunchPad/pr-preview/pr-3527/api/rocket.surgery.launchpad.scalar/scalarjoint.md)
- Kind: `Methods`
- Members: `2`

Serves the application's OpenAPI documents at `/openapi/{documentName}.json` and the Scalar viewer at `/scalar`, in every environment, with every document in the viewer: the `v1` document and one for each audience and version of the operations ( `LaunchPadOpenApiDocumentsJoint`). Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3527-merge.Sha.82ef412db22c5c1a4bc2f3df1901856eb3e5ba2c/src/Scalar/Joints/ScalarJoint.cs#L41-L43)

Register the Service part.

```csharp
public class ScalarJoint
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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3527-merge.Sha.82ef412db22c5c1a4bc2f3df1901856eb3e5ba2c/src/Scalar/Joints/ScalarJoint.cs#L48-L55)

Register the HostCreated part.

```csharp
public class ScalarJoint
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
