# AuthorizationAspNetCoreJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Type: [AuthorizationAspNetCoreJoint](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.authorization.aspnetcore/authorizationaspnetcorejoint.md)
- Kind: `Methods`
- Members: `1`

Registers who the caller is in an HTTP request, a Blazor Server session and a call to a SignalR hub, and what refuses a call at an endpoint with `AspNetCore.RequireAccessOfAttribute`1`. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.eb774a7df4a0f4a8f41b50ef65c7b0333d7f1a99/foundation/src/Authorization.AspNetCore/Joints/AuthorizationAspNetCoreJoint.cs#L34-L57)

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
