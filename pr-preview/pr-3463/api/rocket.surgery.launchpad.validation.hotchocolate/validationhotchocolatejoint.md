# ValidationHotChocolateJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Version: `2.0.1-pr.1379`
- Namespace: `Rocket.Surgery.LaunchPad.HotChocolate.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3463-merge.Sha.e43178c13ecf4b2d814b8c5f295474d227c1a2ff/src/Validation.HotChocolate/Joints/ValidationHotChocolateJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Reports each failure of a request LaunchPad's validators rejected as a GraphQL `VALIDATION` error, and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) as an extension of its result. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.HotChocolate.Joints;

public class ValidationHotChocolateJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

Adds the [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter.md) to the GraphQL builder the other GraphQL joints share. Runs after the `Joints.GraphqlJoint`, so the filter comes after LaunchPad's error filter, which rebuilds every error from its exception and would collapse the one error per failure this filter reports.

## Constructors

- [ValidationHotChocolateJoint](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3463/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
