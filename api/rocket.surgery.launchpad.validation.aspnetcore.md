# Rocket.Surgery.LaunchPad.Validation.AspNetCore

- Package: `Rocket.Surgery.LaunchPad.Validation.AspNetCore`
- Version: `2.0.1-beta.683`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/foundation/src/Validation.AspNetCore)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.AspNetCore)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.Joints

- [ValidationOpenApiJoint](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapijoint.md) -- `class` -- Adds the [ValidationOpenApiSchemaTransformer](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapischematransformer.md) to every OpenAPI document, so the rules of LaunchPad's validators show in the schemas. Implements the `Joints.IServiceJoint`
- [ValidationProblemDetailsJoint](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint.md) -- `class` -- Turns a `Validation.ValidationFailedException` into a 422 with [ValidationFailedProblemDetails](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md), for controllers and for the exception handler alike (which is what answers one thrown while a result is written, as by a stream), and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) in a header of its response. Implements the `Joints.IServiceJoint`

### Rocket.Surgery.LaunchPad.AspNetCore.OpenApi

- [ValidationOpenApiSchemaTransformer](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapischematransformer.md) -- `class` `sealed` -- Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.

### Rocket.Surgery.LaunchPad.AspNetCore.Validation

- [ValidationFailedProblemDetails](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) -- `class` -- The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about, and the warnings and information that came with them.
- [ValidationFailureDetail](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md) -- `record` -- One rule a request did not meet.
