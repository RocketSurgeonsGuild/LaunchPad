# Rocket.Surgery.LaunchPad.Scalar

- Package: `Rocket.Surgery.LaunchPad.Scalar`
- Version: `2.0.1-beta.683`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/openapi/src/Scalar/Joints)
- NuGet: [Rocket.Surgery.LaunchPad.Scalar](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Scalar)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.Joints

- [ScalarJoint](/LaunchPad/api/rocket.surgery.launchpad.scalar/scalarjoint.md) -- `class` -- Serves the application's OpenAPI documents at `/openapi/{documentName}.json` and the Scalar viewer at `/scalar`, in every environment, with every document in the viewer: the `v1` document and one for each audience and version of the operations ( `LaunchPadOpenApiDocumentsJoint`), then each `AspNetCore.ApiDocument` another package or the application registered. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`
