# Rocket.Surgery.LaunchPad.Scalar

- Package: `Rocket.Surgery.LaunchPad.Scalar`
- Version: `2.0.1-pr.1463`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/Scalar/Joints)
- NuGet: [Rocket.Surgery.LaunchPad.Scalar](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Scalar)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.Joints

- [ScalarJoint](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.scalar/scalarjoint.md) -- `class` -- Serves the application's OpenAPI documents at `/openapi/{documentName}.json` and the Scalar viewer at `/scalar`, in every environment, with every document in the viewer: the `v1` document and one for each audience and version of the operations ( `LaunchPadOpenApiDocumentsJoint`), then each `AspNetCore.ApiDocument` another package or the application registered. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`
