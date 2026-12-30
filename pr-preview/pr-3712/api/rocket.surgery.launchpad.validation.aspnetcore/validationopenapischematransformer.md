# ValidationOpenApiSchemaTransformer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Version: `2.0.1-pr.1601`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.OpenApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/foundation/src/Validation.AspNetCore/OpenApi/ValidationOpenApiSchemaTransformer.cs)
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

The rules come from the `Validation.ValidationManifest` the generator writes for every validated type, whichever way they were declared: attributes, a `Validate` function, a base class, an interface, `[InheritFrom]`. A schema property is matched to its member through the member System.Text.Json serializes it from. Rules a schema can't state ( `Must`, a comparison with another member, a rule under a condition, a warning, a pattern ECMA-262 can't express) are left out.

## Constructors

- [ValidationOpenApiSchemaTransformer(IEnumerable<ValidationManifest>)](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapischematransformer/constructors.md#constructor-ienumerable-validationmanifest) -- Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.

## Methods

- [TransformAsync(OpenApiSchema, OpenApiSchemaTransformerContext, CancellationToken)](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapischematransformer/methods.md#transformasync-openapischema-openapischematransformercontext-cancellationtoken) : `Task` -- Transforms the specified OpenAPI schema.
