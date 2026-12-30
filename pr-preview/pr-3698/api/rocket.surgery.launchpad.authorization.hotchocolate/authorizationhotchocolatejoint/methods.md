# AuthorizationHotChocolateJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Type: [AuthorizationHotChocolateJoint](/LaunchPad/pr-preview/pr-3698/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint.md)
- Kind: `Methods`
- Members: `1`

Gives the service scopes Hot Chocolate opens the caller of their GraphQL operation: those of query resolvers, of operations over a WebSocket and of a subscription's events. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3698-merge.Sha.6913ef11879b20e5be0e4b2e21931f1c1d6c20f3/src/Authorization.HotChocolate/Joints/AuthorizationHotChocolateJoint.cs#L32-L39)

Register the Service part.

```csharp
public class AuthorizationHotChocolateJoint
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
