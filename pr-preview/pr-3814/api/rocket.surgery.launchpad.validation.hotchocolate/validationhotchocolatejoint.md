# ValidationHotChocolateJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.HotChocolate.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3814-merge.Sha.390d318c365bebc7cf08bbc729f77adf6bb117a4/hotchocolate/src/Validation.HotChocolate/Joints/ValidationHotChocolateJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Reports a request LaunchPad's validators rejected as one GraphQL error with all of its failures, and sends the warnings of a request, accepted or not ( `Validation.ValidationNotices`), as an extension of its result. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.HotChocolate.Joints;

public sealed class ValidationHotChocolateJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

Adds the [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter.md) to the GraphQL builder the other GraphQL joints share. Runs after the `Joints.GraphqlJoint`, so the filter comes after LaunchPad's error filter, which makes one error of all the failures for an application without this package, without the name of the case.

## Constructors

- [ValidationHotChocolateJoint](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
