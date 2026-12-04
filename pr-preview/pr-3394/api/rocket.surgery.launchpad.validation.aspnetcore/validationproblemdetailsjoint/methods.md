# ValidationProblemDetailsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3394/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationProblemDetailsJoint](/LaunchPad/pr-preview/pr-3394/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint.md)
- Kind: `Methods`
- Members: `1`

Turns a `Validation.ValidationFailedException` into a 422 with [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3394/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md), for controllers and for the exception handler alike, and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) in a header of its response. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3394-merge.Sha.55c0aadbb43a32209b2e8c2e5d425b1f7b62e174/src/Validation.AspNetCore/Joints/ValidationProblemDetailsJoint.cs#L35-L49)

Register the Service part.

```csharp
public class ValidationProblemDetailsJoint
{
    public void Register(
        IDovetailContext context,
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `services` (`IServiceCollection`)
