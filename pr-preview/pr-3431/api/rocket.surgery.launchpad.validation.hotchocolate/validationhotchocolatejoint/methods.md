# ValidationHotChocolateJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3431/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationHotChocolateJoint](/LaunchPad/pr-preview/pr-3431/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint.md)
- Kind: `Methods`
- Members: `1`

Reports each failure of a request LaunchPad's validators rejected as a GraphQL `VALIDATION` error, and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) as an extension of its result. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3431-merge.Sha.1d9195bdf7da54a0021591835c5de4ea0acb730d/src/Validation.HotChocolate/Joints/ValidationHotChocolateJoint.cs#L29-L34)

Register the Service part.

```csharp
public class ValidationHotChocolateJoint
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
