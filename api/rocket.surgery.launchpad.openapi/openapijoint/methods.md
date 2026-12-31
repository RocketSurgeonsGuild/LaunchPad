# OpenApiJoint Methods

- Package: [Rocket.Surgery.LaunchPad.OpenApi](/LaunchPad/api/rocket.surgery.launchpad.openapi.md)
- Type: [OpenApiJoint](/LaunchPad/api/rocket.surgery.launchpad.openapi/openapijoint.md)
- Kind: `Methods`
- Members: `1`

Registers OpenAPI document generation, with the LaunchPad schema and operation transformers on every document. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.a68fecf71677f75e1bbf2769a8fdc7a45ba763d0/openapi/src/OpenApi/Joints/OpenApiJoint.cs#L26-L64)

Registers the specified context.

```csharp
public sealed class OpenApiJoint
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
  The context.
- `services` (`IServiceCollection`)
  The service collection.
