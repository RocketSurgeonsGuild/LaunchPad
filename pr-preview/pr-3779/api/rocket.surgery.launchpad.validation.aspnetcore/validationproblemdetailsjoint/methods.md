# ValidationProblemDetailsJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationProblemDetailsJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.validation.aspnetcore/validationproblemdetailsjoint.md)
- Kind: `Methods`
- Members: `1`

Turns a `Validation.ValidationFailedException` into a 422 with [ValidationFailedProblemDetails](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailedproblemdetails.md), for controllers and for the exception handler alike (which is what answers one thrown while a result is written, as by a stream), and sends the warnings of a request, accepted or rejected, ( `Validation.ValidationNotices`) in a header of its response. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/foundation/src/Validation.AspNetCore/Joints/ValidationProblemDetailsJoint.cs#L34-L54)

Register the Service part.

```csharp
public sealed class ValidationProblemDetailsJoint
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
