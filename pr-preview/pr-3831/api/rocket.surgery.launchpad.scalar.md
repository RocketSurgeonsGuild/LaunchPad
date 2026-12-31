# Rocket.Surgery.LaunchPad.Scalar

- Package: `Rocket.Surgery.LaunchPad.Scalar`
- Version: `2.0.1-pr.1560`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3831-merge.Sha.b0a6fd66c8e9fdf4baec23597d62b9fcbbc18ae5/openapi/src/Scalar/Joints)
- NuGet: [Rocket.Surgery.LaunchPad.Scalar](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Scalar)

## Namespaces

### Rocket.Surgery.LaunchPad.Scalar.Joints

- [ScalarJoint](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.scalar/scalarjoint.md) -- `class` `sealed` -- Serves the application's OpenAPI documents at `/openapi/{documentName}.json` and the Scalar viewer at `/scalar`, in every environment, with every document in the viewer: the `v1` document and one for each audience and version of the operations ( `LaunchPadOpenApiDocumentsJoint`), then each `AspNetCore.ApiDocument` another package or the application registered. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`
