# Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore

- Package: `Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore`
- Version: `2.0.1-pr.1341`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3412-merge.Sha.589b399b5538bc459a0392e203bb0798c2370fea/src/ZeroAlloc.AspNetCore)
- NuGet: [Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.ZeroAlloc.AspNetCore)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.Joints

- [ZeroAllocOpenApiJoint](/LaunchPad/pr-preview/pr-3412/api/rocket.surgery.launchpad.zeroalloc.aspnetcore/zeroallocopenapijoint.md) -- `class` -- Adds the [ZeroAllocOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3412/api/rocket.surgery.launchpad.zeroalloc.aspnetcore/zeroallocopenapischematransformer.md) to every OpenAPI document, so the ZeroAlloc.Validation rules show in the schemas. Implements the `Joints.IServiceJoint`

### Rocket.Surgery.LaunchPad.AspNetCore.OpenApi

- [ZeroAllocOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3412/api/rocket.surgery.launchpad.zeroalloc.aspnetcore/zeroallocopenapischematransformer.md) -- `class` `sealed` -- Describes the ZeroAlloc.Validation attributes of a type's properties in its OpenAPI schema: required properties, lengths, ranges, patterns and e-mail addresses. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.
