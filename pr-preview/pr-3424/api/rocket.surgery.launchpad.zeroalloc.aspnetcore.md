# Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore

- Package: `Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore`
- Version: `2.0.1-pr.1350`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3424-merge.Sha.7e287d95b57d3080acff68289a98d586e0be8bbc/src/ZeroAlloc.AspNetCore)
- NuGet: [Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.Joints

- [ZeroAllocOpenApiJoint](/LaunchPad/pr-preview/pr-3424/api/rocket.surgery.launchpad.zeroalloc.aspnetcore/zeroallocopenapijoint.md) -- `class` -- Adds the [ZeroAllocOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3424/api/rocket.surgery.launchpad.zeroalloc.aspnetcore/zeroallocopenapischematransformer.md) to every OpenAPI document, so the ZeroAlloc.Validation rules show in the schemas. Implements the `Joints.IServiceJoint`

### Rocket.Surgery.LaunchPad.AspNetCore.OpenApi

- [ZeroAllocOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3424/api/rocket.surgery.launchpad.zeroalloc.aspnetcore/zeroallocopenapischematransformer.md) -- `class` `sealed` -- Describes the ZeroAlloc.Validation attributes of a type's properties in its OpenAPI schema: required properties, lengths, ranges, patterns and e-mail addresses. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.
