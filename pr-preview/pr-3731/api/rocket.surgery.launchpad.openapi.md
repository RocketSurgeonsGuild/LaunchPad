# Rocket.Surgery.LaunchPad.OpenApi

- Package: `Rocket.Surgery.LaunchPad.OpenApi`
- Version: `2.0.1-pr.1769`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3731-merge.Sha.bc57f6394bed56f2b26d79a03565b3d03ef24997/openapi/src/OpenApi)
- NuGet: [Rocket.Surgery.LaunchPad.OpenApi](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.OpenApi)

## Namespaces

### Rocket.Surgery.LaunchPad.OpenApi

- [ValidationOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer.md) -- `class` `sealed` -- Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.

### Rocket.Surgery.LaunchPad.OpenApi.Joints

- [OpenApiJoint](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.openapi/openapijoint.md) -- `class` `sealed` -- Registers OpenAPI document generation, with the LaunchPad schema and operation transformers on every document. Implements the `Joints.IServiceJoint`
- [ValidationOpenApiJoint](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.openapi/validationopenapijoint.md) -- `class` `sealed` -- Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.openapi/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`
