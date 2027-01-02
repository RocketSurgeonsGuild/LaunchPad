# ValidationOpenApiJoint Methods

- Package: [Rocket.Surgery.LaunchPad.OpenApi](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.openapi.md)
- Type: [ValidationOpenApiJoint](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.openapi/validationopenapijoint.md)
- Kind: `Methods`
- Members: `1`

Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/openapi/src/OpenApi/Joints/ValidationOpenApiJoint.cs#L24)

Register the Service part.

```csharp
public sealed class ValidationOpenApiJoint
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
