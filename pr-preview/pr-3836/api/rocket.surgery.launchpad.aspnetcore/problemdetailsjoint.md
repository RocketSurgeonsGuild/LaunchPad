# ProblemDetailsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/foundation/src/AspNetCore/Joints/ProblemDetailsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Registers problem details, and answers the LaunchPad exceptions the exception handler catches with their status and what they say. Rocket.Surgery.LaunchPad.AspNetCore.Mvc also fills in their title and type from MVC's client error mapping. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Joints;

public sealed class ProblemDetailsJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

A stream has no response to answer with, so a stream request reports a failure by throwing ( `Foundation.NotFoundException`, `Foundation.NotAuthenticatedException`, `Foundation.NotAuthorizedException`, `Foundation.RequestFailedException`), when its first item is asked for: that is while the result is written, where only the exception handler ( `UseExceptionHandler()`) catches it. A refused caller gets the problem details of the `Foundation.Unauthorized` or `Foundation.Forbidden` case of a union response.

## Constructors

- [ProblemDetailsJoint](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.aspnetcore/problemdetailsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.aspnetcore/problemdetailsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
