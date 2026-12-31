# AuthorizationJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization.md)
- Type: [AuthorizationJoint](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization/authorizationjoint.md)
- Kind: `Methods`
- Members: `1`

Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, the `Foundation.IIdempotencyScope` that keeps the stored answers of callers apart, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.9628c6da2ac4002948f101fed0b3d70a31419f37/foundation/src/Authorization/Joints/AuthorizationJoint.cs#L29-L47)

Register the Service part.

```csharp
public sealed class AuthorizationJoint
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
