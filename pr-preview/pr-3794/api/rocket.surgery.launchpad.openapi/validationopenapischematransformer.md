# ValidationOpenApiSchemaTransformer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.OpenApi](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.openapi.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.OpenApi`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3794-merge.Sha.62692baa2ca1ec8fe8c93736580a3c230de85c0a/openapi/src/OpenApi/ValidationOpenApiSchemaTransformer.cs)
- Implements: `IOpenApiSchemaTransformer`

Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.OpenApi;

public sealed class ValidationOpenApiSchemaTransformer
    : Microsoft.AspNetCore.OpenApi.IOpenApiSchemaTransformer
{
    // ...
}
```

## Remarks

The rules come from the `Validation.ValidationManifest` the generator writes for every validated type, whichever way they were declared: attributes, a `Validate` function, a base class, an interface, `[InheritFrom]`. A schema property is matched to its member through the member System.Text.Json serializes it from. Rules a schema can't state ( `Must`, a comparison with another member, a rule under a condition, a warning, a pattern ECMA-262 can't express) are left out.

## Constructors

- [ValidationOpenApiSchemaTransformer(IEnumerable<ValidationManifest>)](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer/constructors.md#constructor-ienumerable-validationmanifest) -- Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.

## Methods

- [TransformAsync(OpenApiSchema, OpenApiSchemaTransformerContext, CancellationToken)](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer/methods.md#transformasync-openapischema-openapischematransformercontext-cancellationtoken) : `Task` -- Transforms the specified OpenAPI schema.
