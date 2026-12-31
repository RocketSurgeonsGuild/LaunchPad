# Rocket.Surgery.LaunchPad.Validation.Grpc

- Package: `Rocket.Surgery.LaunchPad.Validation.Grpc`
- Version: `2.0.1-pr.1585`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3839-merge.Sha.2c498e497189b9cf0bd45bf40ba0b5870d4008b7/grpc/src/Validation.Grpc/Joints)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.Grpc](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.Grpc)

## Namespaces

### Rocket.Surgery.LaunchPad.Validation.Grpc.Joints

- [ValidationGrpcJoint](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint.md) -- `class` `sealed` -- Turns a `Validation.ValidationFailedException` into an `StatusCode.InvalidArgument` status with the failures in a trailer, and sends the warnings of a call in a trailer too, whether it succeeded or not. Implements the `Joints.IServiceJoint`
