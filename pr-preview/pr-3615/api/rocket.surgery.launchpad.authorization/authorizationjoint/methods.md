# AuthorizationJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.authorization.md)
- Type: [AuthorizationJoint](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.authorization/authorizationjoint.md)
- Kind: `Methods`
- Members: `1`

Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3615-merge.Sha.d1d8f79b1862bf92b243ecbd7eeb8723ee36b1a4/src/Authorization/Joints/AuthorizationJoint.cs#L24-L41)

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
