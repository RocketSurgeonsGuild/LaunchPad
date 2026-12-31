# AuthorizationHotChocolateJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Type: [AuthorizationHotChocolateJoint](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint.md)
- Kind: `Methods`
- Members: `1`

Gives the service scopes Hot Chocolate opens the caller of their GraphQL operation: those of query resolvers, of operations over a WebSocket and of a subscription's events. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3814-merge.Sha.390d318c365bebc7cf08bbc729f77adf6bb117a4/hotchocolate/src/Authorization.HotChocolate/Joints/AuthorizationHotChocolateJoint.cs#L32-L39)

Register the Service part.

```csharp
public sealed class AuthorizationHotChocolateJoint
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
