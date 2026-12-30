# ScalarJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Scalar](/LaunchPad/pr-preview/pr-3705/api/rocket.surgery.launchpad.scalar.md)
- Type: [ScalarJoint](/LaunchPad/pr-preview/pr-3705/api/rocket.surgery.launchpad.scalar/scalarjoint.md)
- Kind: `Methods`
- Members: `2`

Serves the application's OpenAPI documents at `/openapi/{documentName}.json` and the Scalar viewer at `/scalar`, in every environment, with every document in the viewer: the `v1` document and one for each audience and version of the operations ( `LaunchPadOpenApiDocumentsJoint`), then each `AspNetCore.ApiDocument` another package or the application registered. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3705-merge.Sha.0addd16c214354d97915498d87c0ee74c691457d/openapi/src/Scalar/Joints/ScalarJoint.cs#L44-L46)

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3705-merge.Sha.0addd16c214354d97915498d87c0ee74c691457d/openapi/src/Scalar/Joints/ScalarJoint.cs#L51-L64)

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
