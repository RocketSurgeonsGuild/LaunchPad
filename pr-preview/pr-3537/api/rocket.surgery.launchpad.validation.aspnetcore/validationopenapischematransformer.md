# ValidationOpenApiSchemaTransformer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Version: `2.0.1-pr.1474`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.OpenApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.5fa6f4f91a070d3f32d3d5b28426ced5aac354cf/src/Validation.AspNetCore/OpenApi/ValidationOpenApiSchemaTransformer.cs)
- Implements: `IOpenApiSchemaTransformer`

Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

public sealed class ValidationOpenApiSchemaTransformer
    : Microsoft.AspNetCore.OpenApi.IOpenApiSchemaTransformer
{
    // ...
}
```

## Remarks

The rules come from the `Validation.ValidationManifest` the generator writes for every validated type, whichever way they were declared: attributes, a `Validate` function, a base class, an interface, `[InheritFrom]`. A schema property is matched to its member through the member System.Text.Json serializes it from. Rules a schema can't state ( `Must`, a comparison with another member, a rule under a condition, a warning) are left out.

## Constructors

- [ValidationOpenApiSchemaTransformer(IEnumerable<ValidationManifest>)](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapischematransformer/constructors.md#constructor-ienumerable-validationmanifest) -- Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.

## Methods

- [TransformAsync(OpenApiSchema, OpenApiSchemaTransformerContext, CancellationToken)](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapischematransformer/methods.md#transformasync-openapischema-openapischematransformercontext-cancellationtoken) : `Task` -- Transforms the specified OpenAPI schema.
