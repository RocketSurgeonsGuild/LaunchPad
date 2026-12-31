# ValidationOpenApiJoint Methods

- Package: [Rocket.Surgery.LaunchPad.OpenApi](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.openapi.md)
- Type: [ValidationOpenApiJoint](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.openapi/validationopenapijoint.md)
- Kind: `Methods`
- Members: `1`

Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/openapi/src/OpenApi/Joints/ValidationOpenApiJoint.cs#L24)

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
