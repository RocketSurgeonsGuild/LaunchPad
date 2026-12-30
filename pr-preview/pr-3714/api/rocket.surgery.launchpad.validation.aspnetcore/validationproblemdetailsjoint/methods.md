# ValidationProblemDetailsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationProblemDetailsJoint](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint.md)
- Kind: `Methods`
- Members: `1`

Turns a `Validation.ValidationFailedException` into a 422 with [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md), for controllers and for the exception handler alike (which is what answers one thrown while a result is written, as by a stream), and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) in a header of its response. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.2c2f48de87432074434a9589b1f2c44f0fc87234/foundation/src/Validation.AspNetCore/Joints/ValidationProblemDetailsJoint.cs#L35-L55)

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
