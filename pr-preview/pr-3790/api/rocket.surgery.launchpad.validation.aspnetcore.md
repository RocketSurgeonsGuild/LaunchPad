# Rocket.Surgery.LaunchPad.Validation.AspNetCore

- Package: `Rocket.Surgery.LaunchPad.Validation.AspNetCore`
- Version: `2.0.1-pr.1792`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3790-merge.Sha.c721c33efce040482b75e7ebe8b0b99a58bb717c/foundation/src/Validation.AspNetCore)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.AspNetCore)

## Namespaces

### Rocket.Surgery.LaunchPad.Validation.AspNetCore

- [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md) -- `class` `sealed` -- The problem details for a request LaunchPad's validators rejected: the errors grouped by the path of the member they are about. The warnings and information that came with them are `Validation.ValidationNotices`, which travel in a header of the response.

### Rocket.Surgery.LaunchPad.Validation.AspNetCore.Joints

- [ValidationProblemDetailsJoint](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint.md) -- `class` `sealed` -- Turns a `Validation.ValidationFailedException` into a 422 with [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md), for controllers and for the exception handler alike (which is what answers one thrown while a result is written, as by a stream), and sends the warnings of a request, accepted or rejected, ( `Validation.ValidationNotices`) in a header of its response. Implements the `Joints.IServiceJoint`
