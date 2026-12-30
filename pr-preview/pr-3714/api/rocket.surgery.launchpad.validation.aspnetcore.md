# Rocket.Surgery.LaunchPad.Validation.AspNetCore

- Package: `Rocket.Surgery.LaunchPad.Validation.AspNetCore`
- Version: `2.0.1-pr.1653`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3714-merge.Sha.2c2f48de87432074434a9589b1f2c44f0fc87234/foundation/src/Validation.AspNetCore)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.AspNetCore)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.Joints

- [ValidationProblemDetailsJoint](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint.md) -- `class` -- Turns a `Validation.ValidationFailedException` into a 422 with [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md), for controllers and for the exception handler alike (which is what answers one thrown while a result is written, as by a stream), and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) in a header of its response. Implements the `Joints.IServiceJoint`

### Rocket.Surgery.LaunchPad.AspNetCore.Validation

- [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) -- `class` -- The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about, and the warnings and information that came with them.
- [ValidationFailureDetail](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md) -- `record` -- One rule a request did not meet.
