# Rocket.Surgery.LaunchPad.Validation.Grpc

- Package: `Rocket.Surgery.LaunchPad.Validation.Grpc`
- Version: `2.0.1-pr.1379`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3463-merge.Sha.e43178c13ecf4b2d814b8c5f295474d227c1a2ff/src/Validation.Grpc/Joints)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.Grpc](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.Grpc)

## Namespaces

### Rocket.Surgery.LaunchPad.Grpc.Joints

- [ValidationGrpcJoint](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.validation.grpc/validationgrpcjoint.md) -- `class` -- Turns a `Validation.ValidationFailedException` into an `StatusCode.InvalidArgument` status with the failures in a trailer, and sends the warnings of a call that succeeded in a trailer too. Implements the `Joints.IServiceJoint`
