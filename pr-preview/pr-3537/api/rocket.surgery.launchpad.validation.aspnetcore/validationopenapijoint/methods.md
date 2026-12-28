# ValidationOpenApiJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationOpenApiJoint](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapijoint.md)
- Kind: `Methods`
- Members: `1`

Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/Validation.AspNetCore/Joints/ValidationOpenApiJoint.cs#L26)

Register the Service part.

```csharp
public class ValidationOpenApiJoint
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
