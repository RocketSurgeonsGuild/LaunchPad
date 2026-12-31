# ValidationHotChocolateJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationHotChocolateJoint](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint.md)
- Kind: `Methods`
- Members: `1`

Reports a request LaunchPad's validators rejected as one GraphQL error with all of its failures, and sends the warnings of a request, accepted or not ( `Validation.ValidationNotices`), as an extension of its result. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/hotchocolate/src/Validation.HotChocolate/Joints/ValidationHotChocolateJoint.cs#L28-L33)

Register the Service part.

```csharp
public sealed class ValidationHotChocolateJoint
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
