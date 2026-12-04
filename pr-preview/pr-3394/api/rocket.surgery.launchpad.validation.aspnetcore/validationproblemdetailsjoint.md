# ValidationProblemDetailsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3394/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Version: `2.0.1-pr.1368`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3394-merge.Sha.55c0aadbb43a32209b2e8c2e5d425b1f7b62e174/src/Validation.AspNetCore/Joints/ValidationProblemDetailsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Turns a `Validation.ValidationFailedException` into a 422 with [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3394/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md), for controllers and for the exception handler alike, and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) in a header of its response. Implements the `Joints.IServiceJoint`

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

- [ValidationProblemDetailsJoint](/LaunchPad/pr-preview/pr-3394/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3394/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.ProblemDetailsJoint`
