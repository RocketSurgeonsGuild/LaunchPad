# ValidationHotChocolateJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationHotChocolateJoint](/LaunchPad/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint.md)
- Kind: `Methods`
- Members: `1`

Reports each failure of a request LaunchPad's validators rejected as a GraphQL `VALIDATION` error, and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) as an extension of its result. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.1dc4bd63729aa9f1075d83b738ec2c0cf6fc74f8/src/Validation.HotChocolate/Joints/ValidationHotChocolateJoint.cs#L29-L34)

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
