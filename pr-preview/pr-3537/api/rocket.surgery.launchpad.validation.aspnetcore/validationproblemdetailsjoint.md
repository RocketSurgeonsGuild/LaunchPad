# ValidationProblemDetailsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Version: `2.0.1-pr.1460`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.c5e24821db863a0ba0e633b537e00bbe493df21a/src/Validation.AspNetCore/Joints/ValidationProblemDetailsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Turns a `Validation.ValidationFailedException` into a 422 with [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md), for controllers and for the exception handler alike (which is what answers one thrown while a result is written, as by a stream), and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) in a header of its response. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

public class ValidationProblemDetailsJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

Runs after the `Joints.ProblemDetailsJoint`, so the status code selector it configures is kept for every other exception.

## Constructors

- [ValidationProblemDetailsJoint](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.ProblemDetailsJoint`
