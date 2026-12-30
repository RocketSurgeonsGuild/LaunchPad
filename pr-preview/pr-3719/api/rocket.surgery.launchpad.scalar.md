# Rocket.Surgery.LaunchPad.Scalar

- Package: `Rocket.Surgery.LaunchPad.Scalar`
- Version: `2.0.1-pr.1717`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/openapi/src/Scalar/Joints)
- NuGet: [Rocket.Surgery.LaunchPad.Scalar](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Scalar)

## Namespaces

### Rocket.Surgery.LaunchPad.Scalar.Joints

- [ScalarJoint](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.scalar/scalarjoint.md) -- `class` `sealed` -- Serves the application's OpenAPI documents at `/openapi/{documentName}.json` and the Scalar viewer at `/scalar`, in every environment, with every document in the viewer: the `v1` document and one for each audience and version of the operations ( `LaunchPadOpenApiDocumentsJoint`), then each `AspNetCore.ApiDocument` another package or the application registered. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`
