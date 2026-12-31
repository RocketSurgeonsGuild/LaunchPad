# Rocket.Surgery.LaunchPad.Validation.Grpc

- Package: `Rocket.Surgery.LaunchPad.Validation.Grpc`
- Version: `2.0.1-pr.1896`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/grpc/src/Validation.Grpc/Joints)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.Grpc](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.Grpc)

## Namespaces

### Rocket.Surgery.LaunchPad.Validation.Grpc.Joints

- [ValidationGrpcJoint](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint.md) -- `class` `sealed` -- Turns a `Validation.ValidationFailedException` into an `StatusCode.InvalidArgument` status with the failures in a trailer, and sends the warnings of a call in a trailer too, whether it succeeded or not. Implements the `Joints.IServiceJoint`
