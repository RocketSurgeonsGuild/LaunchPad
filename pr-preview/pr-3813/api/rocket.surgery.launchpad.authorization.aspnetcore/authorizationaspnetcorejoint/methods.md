# AuthorizationAspNetCoreJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Type: [AuthorizationAspNetCoreJoint](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.authorization.aspnetcore/authorizationaspnetcorejoint.md)
- Kind: `Methods`
- Members: `1`

Registers who the caller is in an HTTP request, a Blazor Server session and a call to a SignalR hub, and what refuses a call at an endpoint with `AspNetCore.RequireAccessOfAttribute`1`. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/foundation/src/Authorization.AspNetCore/Joints/AuthorizationAspNetCoreJoint.cs#L34-L57)

Register the Service part.

```csharp
public sealed class AuthorizationAspNetCoreJoint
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
