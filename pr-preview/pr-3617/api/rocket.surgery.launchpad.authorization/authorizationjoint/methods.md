# AuthorizationJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3617/api/rocket.surgery.launchpad.authorization.md)
- Type: [AuthorizationJoint](/LaunchPad/pr-preview/pr-3617/api/rocket.surgery.launchpad.authorization/authorizationjoint.md)
- Kind: `Methods`
- Members: `1`

Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3617/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3617-merge.Sha.cb203f5db44bc3257f79b3fb9e50bed301b565fa/src/Authorization/Joints/AuthorizationJoint.cs#L24-L41)

Register the Service part.

```csharp
public class AuthorizationJoint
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
